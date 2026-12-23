using BuildingBlocks.Behaviors;
using BuildingBlocks.Identity;
using BuildingBlocks.Messages;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace TimeSheetManagement.Tests
{
    /// <summary>A command may attach data only to an active unit of the caller's tenant whose type may own data (D1-14).</summary>
    public class OrgUnitReferenceBehaviorTests
    {
        private static readonly Guid Center = Guid.Parse("11111111-0000-0000-0000-000000000001");
        private static readonly Guid Department = Guid.Parse("11111111-0000-0000-0000-000000000002");
        private static readonly Guid Closed = Guid.Parse("11111111-0000-0000-0000-000000000003");
        private static readonly Guid Untyped = Guid.Parse("11111111-0000-0000-0000-000000000004");
        private static readonly Guid Foreign = Guid.Parse("22222222-0000-0000-0000-000000000001");

        private sealed record NamesUnits(params Guid?[] Units) : IRequest<bool>, IReferencesOrgUnits
        {
            public IEnumerable<Guid?> ReferencedOrgUnitIds() => Units;
        }

        private sealed class Tenant(string? id) : ITenantContext
        {
            public string? TenantId { get; set; } = id;
        }

        private sealed class Directory : IUserDirectory
        {
            public Task<IReadOnlyList<DirectoryOrgUnit>> GetOrgUnitsAsync(string tenantId, CancellationToken cancellationToken = default) =>
                Task.FromResult<IReadOnlyList<DirectoryOrgUnit>>(tenantId != "tenant-a"
                    ? new List<DirectoryOrgUnit> { new(Foreign, "F", "Foreign", true, null, "Center", true) }
                    : new List<DirectoryOrgUnit>
                    {
                        new(Center, "TC", "Times City", true, null, "Center", true),
                        new(Department, "GV", "Teachers", true, Center, "Department", false),
                        new(Closed, "OLD", "Closed", false, null, "Center", true),
                        new(Untyped, "X", "No type", true, null, "", false)
                    });

            public Task<DirectoryUser?> FindByIdAsync(string tenantId, Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
            public Task<IReadOnlyList<DirectoryUser>> GetAllAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
            public Task<IReadOnlyList<DirectoryUser>> GetByIdsAsync(string tenantId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) => throw new NotSupportedException();
            public Task<IReadOnlyList<DirectoryRole>> GetRolesAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
            public Task<IReadOnlyList<DirectoryUser>> GetByPermissionAsync(string tenantId, string permission, bool includeAdministrators, CancellationToken cancellationToken = default) => throw new NotSupportedException();
            public Task<IReadOnlyList<DirectoryUser>> GetByRolesAsync(string tenantId, IReadOnlyCollection<string> roleCodes, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        }

        private static async Task<bool> Run(NamesUnits request, string? tenant)
        {
            var services = new ServiceCollection()
                .AddSingleton<ITenantContext>(new Tenant(tenant))
                .AddSingleton<IUserDirectory>(new Directory())
                .BuildServiceProvider();
            return await new OrgUnitReferenceBehavior<NamesUnits, bool>(services).Handle(request, _ => Task.FromResult(true), default);
        }

        [Fact]
        public async Task AnActiveUnitWhoseTypeMayOwnDataPassesAndNullAndEmptyIdsAreIgnored() =>
            Assert.True(await Run(new NamesUnits(Center, null, Guid.Empty), "tenant-a"));

        [Theory]
        [InlineData("department")]
        [InlineData("closed")]
        [InlineData("untyped")]
        [InlineData("foreign")]
        public async Task AUnitThatMayNotOwnDataIsRefused(string which)
        {
            var id = which switch { "department" => Department, "closed" => Closed, "untyped" => Untyped, _ => Foreign };
            var error = await Assert.ThrowsAsync<ArgumentException>(() => Run(new NamesUnits(Center, id), "tenant-a"));
            Assert.Equal(SharedMessages.OrgUnitUnusable, error.Message);
        }

        [Fact]
        public async Task WithoutATenantNothingIsAccepted() =>
            await Assert.ThrowsAsync<OperationNotAllowedException>(() => Run(new NamesUnits(Center), null));
    }
}
