using BuildingBlocks.Models;
using Domain.Entities.TimeSheet;
using Infrastructure.Database;
using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace TimeSheetManagement.Tests
{
    /// <summary>
    /// Business data is tenant-isolated (Phase 4): a tenant reads, changes, deletes and links only its own rows; with no
    /// tenant nothing is visible or writable.
    /// </summary>
    public class TenantIsolationTests
    {
        private readonly string _database = Guid.NewGuid().ToString();
        private readonly DbContextOptions<MySqlDBContext> _options;
        private readonly DbContextOptions<LegacyDb> _legacyOptions;

        public TenantIsolationTests()
        {
            _options = new DbContextOptionsBuilder<MySqlDBContext>().UseInMemoryDatabase(_database).Options;
            _legacyOptions = new DbContextOptionsBuilder<LegacyDb>().UseInMemoryDatabase(_database).Options;
        }

        /// <summary>The same store without tenant filters or checks: used to put rows there that the migration leaves with no tenant.</summary>
        private sealed class LegacyDb(DbContextOptions<LegacyDb> options) : DbContext(options)
        {
            public DbSet<KPIScale> KPIScales => Set<KPIScale>();
        }

        private static string NewTenant() => Guid.NewGuid().ToString();

        private MySqlDBContext Db(string? tenant) => new(_options, new FixedTenant(tenant));

        private sealed class FixedTenant(string? id) : ITenantContext
        {
            public string? TenantId { get; set; } = id;
        }

        private async Task<ClassRoom> AddClass(string tenant, string code)
        {
            await using var db = Db(tenant);
            var room = new ClassRoom { ClassCode = code, ClassName = code };
            db.ClassRooms.Add(room);
            await db.SaveChangesAsync();
            return room;
        }

        [Fact]
        public async Task ANewRowGetsTheSignedInTenant()
        {
            var a = NewTenant();
            var room = await AddClass(a, "A1");

            Assert.Equal(a, room.TenantId);
        }

        [Fact]
        public async Task ATenantSeesOnlyItsOwnRows()
        {
            var a = NewTenant();
            var b = NewTenant();
            await AddClass(a, "A1");
            await AddClass(a, "A2");
            await AddClass(b, "B1");

            await using var asA = Db(a);
            await using var asB = Db(b);
            Assert.Equal(new[] { "A1", "A2" }, asA.ClassRooms.Select(c => c.ClassCode).OrderBy(c => c).ToArray());
            Assert.Equal(new[] { "B1" }, asB.ClassRooms.Select(c => c.ClassCode).ToArray());
        }

        [Fact]
        public async Task WithoutATenantNothingIsVisibleAndNothingCanBeWritten()
        {
            await AddClass(NewTenant(), "A1");

            await using var anonymous = Db(null);
            Assert.Empty(anonymous.ClassRooms.ToList());
            anonymous.ClassRooms.Add(new ClassRoom { ClassCode = "X" });
            await Assert.ThrowsAsync<OperationNotAllowedException>(() => anonymous.SaveChangesAsync());
        }

        [Fact]
        public async Task AnotherTenantsRowCannotBeLookedUpById()
        {
            var a = NewTenant();
            var room = await AddClass(a, "A1");

            await using var asB = Db(NewTenant());
            await Assert.ThrowsAsync<KeyNotFoundException>(() => new Repository<ClassRoom>(asB).GetByIdAsync(room.Id));
            await using var asA = Db(a);
            Assert.Equal(room.Id, (await new Repository<ClassRoom>(asA).GetByIdAsync(room.Id)).Id);
        }

        [Fact]
        public async Task AnotherTenantsRowCannotBeUpdatedOrDeleted()
        {
            var a = NewTenant();
            var room = await AddClass(a, "A1");

            // The row comes from a forged request body (or a leak): attached in the other tenant's context.
            await using (var asB = Db(NewTenant()))
            {
                asB.ClassRooms.Update(new ClassRoom { Id = room.Id, TenantId = a, ClassCode = "HACKED" });
                await Assert.ThrowsAsync<OperationNotAllowedException>(() => asB.SaveChangesAsync());
            }
            await using (var asB = Db(NewTenant()))
            {
                asB.ClassRooms.Remove(new ClassRoom { Id = room.Id, TenantId = a });
                await Assert.ThrowsAsync<OperationNotAllowedException>(() => asB.SaveChangesAsync());
            }
            await using var asA = Db(a);
            Assert.Equal("A1", (await asA.ClassRooms.SingleAsync()).ClassCode);
        }

        [Fact]
        public async Task ARowCannotBeMovedToAnotherTenant()
        {
            var a = NewTenant();
            await AddClass(a, "A1");

            await using var asA = Db(a);
            var room = await asA.ClassRooms.SingleAsync();
            room.TenantId = NewTenant();
            await Assert.ThrowsAsync<OperationNotAllowedException>(() => asA.SaveChangesAsync());
        }

        [Fact]
        public async Task ANewRowCannotBeCreatedForAnotherTenant()
        {
            await using var asA = Db(NewTenant());
            asA.ClassRooms.Add(new ClassRoom { ClassCode = "X", TenantId = NewTenant() });

            await Assert.ThrowsAsync<OperationNotAllowedException>(() => asA.SaveChangesAsync());
        }

        [Fact]
        public async Task ARowCannotBeLinkedToAnotherTenantsRow()
        {
            var a = NewTenant();
            var b = NewTenant();
            var classOfA = await AddClass(a, "A1");
            Guid sheetOfB;
            await using (var asB = Db(b))
            {
                var sheet = new TimeSheet { Date = new DateTime(2026, 11, 3), Name = "t", Description = "d" };
                asB.TimeSheets.Add(sheet);
                await asB.SaveChangesAsync();
                sheetOfB = sheet.Id;
            }

            await using var asB2 = Db(b);
            asB2.ClassRoomTimeSheets.Add(new ClassRoomTimeSheet { ClassRoomId = classOfA.Id, TimeSheetId = sheetOfB, NumberOfStudent = 1 });
            await Assert.ThrowsAsync<OperationNotAllowedException>(() => asB2.SaveChangesAsync());
        }

        [Fact]
        public async Task RowsOfTheSameTenantCanBeLinked()
        {
            var a = NewTenant();
            var room = await AddClass(a, "A1");

            await using var asA = Db(a);
            var sheet = new TimeSheet { Date = new DateTime(2026, 11, 3), Name = "t", Description = "d" };
            asA.TimeSheets.Add(sheet);
            // The sheet is created in the same save: it is stamped with the same tenant, so the link is fine.
            asA.ClassRoomTimeSheets.Add(new ClassRoomTimeSheet { ClassRoomId = room.Id, TimeSheetId = sheet.Id, NumberOfStudent = 2 });
            await asA.SaveChangesAsync();

            Assert.Equal(1, await asA.ClassRoomTimeSheets.CountAsync());
        }

        [Fact]
        public async Task EveryTenantGetsItsOwnDefaultCatalogsOnce()
        {
            var a = NewTenant();
            var b = NewTenant();

            await using (var db = Db(a)) await new TenantInitializer(db, NullLogger<TenantInitializer>.Instance).EnsureAsync(a);
            await using (var db = Db(a)) await new TenantInitializer(db, NullLogger<TenantInitializer>.Instance).EnsureAsync(a);
            await using (var db = Db(b)) await new TenantInitializer(db, NullLogger<TenantInitializer>.Instance).EnsureAsync(b);

            foreach (var tenant in new[] { a, b })
            {
                await using var db = Db(tenant);
                Assert.Equal((16, 7, 1, 1), (await db.KPICriterias.CountAsync(), await db.KPIScales.CountAsync(),
                    await db.TaxContractTypes.CountAsync(t => t.IsDefault && t.Code == "DEFAULT"), await db.TaxRules.CountAsync()));
            }
            // The two copies are separate rows.
            await using var asA = Db(a);
            await using var asB = Db(b);
            Assert.Empty((await asA.KPIScales.Select(s => s.Id).ToListAsync()).Intersect(await asB.KPIScales.Select(s => s.Id).ToListAsync()));
        }

        [Fact]
        public async Task DefaultsAreNotCreatedWhileTheExistingDataIsStillUnassigned()
        {
            var a = NewTenant();
            // What the migration leaves behind: existing rows with no tenant yet (the assign-to-tenant script has not run).
            await using (var legacy = new LegacyDb(_legacyOptions))
            {
                legacy.KPIScales.Add(new KPIScale { Grade = "Cũ", Factor = 1m, TenantId = string.Empty });
                await legacy.SaveChangesAsync();
            }

            await using (var db = Db(a)) await new TenantInitializer(db, NullLogger<TenantInitializer>.Instance).EnsureAsync(a);

            // The scale is waiting to be assigned, so no second set is created; the tables with no such rows get theirs.
            await using (var check = Db(a))
            {
                Assert.Empty(await check.KPIScales.ToListAsync());
                Assert.Equal((16, 1), (await check.KPICriterias.CountAsync(), await check.TaxContractTypes.CountAsync()));
            }

            // The script assigns the old row to the tenant; nothing is seeded on top of it afterwards.
            await using (var legacy = new LegacyDb(_legacyOptions))
            {
                (await legacy.KPIScales.SingleAsync()).TenantId = a;
                await legacy.SaveChangesAsync();
            }
            await using (var db = Db(a)) await new TenantInitializer(db, NullLogger<TenantInitializer>.Instance).EnsureAsync(a);
            await using var after = Db(a);
            Assert.Equal(new[] { "Cũ" }, await after.KPIScales.Select(x => x.Grade).ToArrayAsync());
        }

        [Fact]
        public async Task ATenantThatAlreadyHasCatalogsKeepsThemUntouched()
        {
            var a = NewTenant();
            await using (var db = Db(a))
            {
                db.KPIScales.Add(new KPIScale { Grade = "Riêng", Factor = 1.5m });
                await db.SaveChangesAsync();
            }

            await using (var db = Db(a)) await new TenantInitializer(db, NullLogger<TenantInitializer>.Instance).EnsureAsync(a);

            await using var check = Db(a);
            Assert.Equal(new[] { "Riêng" }, await check.KPIScales.Select(s => s.Grade).ToArrayAsync());
        }
    }
}
