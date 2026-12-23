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

        public TenantIsolationTests()
        {
            _options = new DbContextOptionsBuilder<MySqlDBContext>().UseInMemoryDatabase(_database).Options;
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
    }
}
