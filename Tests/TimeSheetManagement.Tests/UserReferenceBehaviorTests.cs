using BuildingBlocks.Behaviors;
using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace TimeSheetManagement.Tests
{
    /// <summary>A command may name only users of the caller's own tenant (a teacher id is not a database foreign key).</summary>
    public class UserReferenceBehaviorTests
    {
        private static readonly Guid Mine = Guid.Parse("11111111-0000-0000-0000-000000000001");
        private static readonly Guid Theirs = Guid.Parse("22222222-0000-0000-0000-000000000002");

        private sealed record NamesUsers(params Guid?[] Users) : IRequest<bool>, IReferencesUsers
        {
            public IEnumerable<Guid?> ReferencedUserIds() => Users;
        }

        private sealed record NamesNobody : IRequest<bool>;

        private sealed class Tenant(string? id) : ITenantContext
        {
            public string? TenantId { get; set; } = id;
        }

        /// <summary>Knows only the users of "tenant-a" and counts how often it was asked.</summary>
        private sealed class Directory : IUserDirectory
        {
            public int Asked { get; private set; }

            public Task<DirectoryUser?> FindByIdAsync(string tenantId, Guid id, CancellationToken cancellationToken = default)
            {
                Asked++;
                return Task.FromResult(tenantId == "tenant-a" && id == Mine ? new DirectoryUser(id, "an", "an@x", "An") : null);
            }

            public Task<IReadOnlyList<DirectoryUser>> GetAllAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
            public Task<IReadOnlyList<DirectoryUser>> GetByIdsAsync(string tenantId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) => throw new NotSupportedException();
            public Task<IReadOnlyList<DirectoryRole>> GetRolesAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
            public Task<IReadOnlyList<DirectoryUser>> GetByPermissionAsync(string tenantId, string permission, bool includeAdministrators, CancellationToken cancellationToken = default) => throw new NotSupportedException();
            public Task<IReadOnlyList<DirectoryUser>> GetByRolesAsync(string tenantId, IReadOnlyCollection<string> roleCodes, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        }

        private static async Task<bool> Run<T>(T request, string? tenant, Directory directory) where T : notnull
        {
            var services = new ServiceCollection()
                .AddSingleton<ITenantContext>(new Tenant(tenant))
                .AddSingleton<IUserDirectory>(directory)
                .BuildServiceProvider();
            var behavior = new UserReferenceBehavior<T, bool>(services);
            return await behavior.Handle(request, _ => Task.FromResult(true), default);
        }

        [Fact]
        public async Task AUserOfTheTenantPassesAndNullAndEmptyIdsAreIgnored()
        {
            var directory = new Directory();

            Assert.True(await Run(new NamesUsers(Mine, null, Guid.Empty, Mine), "tenant-a", directory));
            Assert.Equal(1, directory.Asked);
        }

        [Fact]
        public async Task AUserOfAnotherTenantIsRefused()
        {
            var directory = new Directory();

            var error = await Assert.ThrowsAsync<ArgumentException>(() => Run(new NamesUsers(Mine, Theirs), "tenant-a", directory));
            Assert.Equal(UserReferenceBehavior<NamesUsers, bool>.NotInTenantMessage, error.Message);
            // The same id is not a user of this tenant when asked from another one.
            await Assert.ThrowsAsync<ArgumentException>(() => Run(new NamesUsers(Mine), "tenant-b", directory));
        }

        [Fact]
        public async Task ACommandThatNamesNobodyNeverAsksTheDirectory()
        {
            var directory = new Directory();

            Assert.True(await Run(new NamesNobody(), "tenant-a", directory));
            Assert.True(await Run(new NamesUsers(null, Guid.Empty), "tenant-a", directory));
            Assert.Equal(0, directory.Asked);
        }

        [Fact]
        public async Task WithoutATenantNoUserCanBeNamed()
        {
            await Assert.ThrowsAsync<OperationNotAllowedException>(() => Run(new NamesUsers(Mine), null, new Directory()));
        }
    }
}
