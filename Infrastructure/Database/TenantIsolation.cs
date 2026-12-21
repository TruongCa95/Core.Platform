using System.Linq.Expressions;
using System.Reflection;
using BuildingBlocks.Models;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Infrastructure.Database
{
    /// <summary>
    /// Tenant isolation of the business data (Phase 4): every <see cref="BaseEntity"/> row belongs to one tenant.
    /// <list type="bullet">
    /// <item>Reads: a global query filter limits every query to the signed-in user's tenant. With no tenant (no
    ///   signed-in user) nothing is visible.</item>
    /// <item>Writes: a new row gets the user's tenant; a changed or deleted row must already be the user's; a row
    ///   cannot be moved to another tenant; a reference to a row of another tenant is refused.</item>
    /// </list>
    /// </summary>
    internal static class TenantIsolation
    {
        public const int TenantIdLength = 64;

        public const string NoTenantMessage = "Không xác định được đơn vị của bạn, nên không thể thay đổi dữ liệu.";
        public const string OtherTenantMessage = "Dữ liệu không thuộc đơn vị của bạn.";

        private static readonly MethodInfo ExistingIdsMethod =
            typeof(TenantIsolation).GetMethod(nameof(ExistingIdsAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

        /// <summary>Adds the tenant filter and the TenantId column settings to every tenant-owned entity of the model.</summary>
        public static void Apply(ModelBuilder modelBuilder, MySqlDBContext context)
        {
            var currentTenant = Expression.Property(Expression.Constant(context), nameof(MySqlDBContext.CurrentTenantId));
            foreach (var entityType in modelBuilder.Model.GetEntityTypes().Where(t => typeof(BaseEntity).IsAssignableFrom(t.ClrType)))
            {
                modelBuilder.Entity(entityType.ClrType).Property(nameof(BaseEntity.TenantId)).HasMaxLength(TenantIdLength).IsRequired();

                // Only the root of a hierarchy can carry the filter; every entity here is its own root.
                if (entityType.BaseType != null) continue;
                var row = Expression.Parameter(entityType.ClrType, "e");
                var sameTenant = Expression.AndAlso(
                    Expression.NotEqual(currentTenant, Expression.Constant(null, typeof(string))),
                    Expression.Equal(Expression.Property(row, nameof(BaseEntity.TenantId)), currentTenant));
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(Expression.Lambda(sameTenant, row));
            }
        }

        /// <summary>Stamps and checks the tracked changes against the tenant; throws when any row is not the tenant's.</summary>
        public static async Task EnforceAsync(MySqlDBContext context, string? tenant, CancellationToken cancellationToken)
        {
            var changed = context.ChangeTracker.Entries<BaseEntity>()
                .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                .ToList();
            if (changed.Count == 0) return;
            if (string.IsNullOrWhiteSpace(tenant)) throw new OperationNotAllowedException(NoTenantMessage);

            foreach (var entry in changed)
            {
                var entity = entry.Entity;
                if (entry.State == EntityState.Added)
                {
                    if (string.IsNullOrEmpty(entity.TenantId)) entity.TenantId = tenant;
                    else if (!string.Equals(entity.TenantId, tenant, StringComparison.Ordinal)) throw new OperationNotAllowedException(OtherTenantMessage);
                    continue;
                }

                // The row as it was loaded is what counts: an update of a row of another tenant, or an attempt to move
                // a row to another tenant, is refused.
                var original = entry.Property(nameof(BaseEntity.TenantId)).OriginalValue as string;
                if (!string.Equals(original, tenant, StringComparison.Ordinal) || !string.Equals(entity.TenantId, tenant, StringComparison.Ordinal))
                    throw new OperationNotAllowedException(OtherTenantMessage);
            }

            await EnsureReferencesInTenantAsync(context, changed.Where(e => e.State != EntityState.Deleted).ToList(), cancellationToken);
        }

        /// <summary>
        /// Every foreign key of a new or changed row must point to a row of the same tenant (the query filter hides
        /// the others), so a request body cannot link a row to another tenant's class, student or timesheet.
        /// </summary>
        private static async Task EnsureReferencesInTenantAsync(
            MySqlDBContext context, IReadOnlyList<EntityEntry<BaseEntity>> entries, CancellationToken cancellationToken)
        {
            var wanted = new Dictionary<Type, HashSet<Guid>>();
            foreach (var entry in entries)
            {
                foreach (var key in entry.Metadata.GetForeignKeys())
                {
                    var principal = key.PrincipalEntityType.ClrType;
                    if (!typeof(BaseEntity).IsAssignableFrom(principal) || key.Properties.Count != 1) continue;
                    var property = entry.Property(key.Properties[0].Name);
                    if (entry.State == EntityState.Modified && !property.IsModified) continue;
                    if (property.CurrentValue is not Guid id || id == Guid.Empty) continue;
                    // Created in this same save: stamped with the same tenant just above.
                    if (context.ChangeTracker.Entries<BaseEntity>().Any(e => e.State == EntityState.Added && e.Entity.Id == id && principal.IsInstanceOfType(e.Entity))) continue;
                    if (!wanted.TryGetValue(principal, out var ids)) wanted[principal] = ids = new HashSet<Guid>();
                    ids.Add(id);
                }
            }

            foreach (var (principal, ids) in wanted)
            {
                var call = ExistingIdsMethod.MakeGenericMethod(principal);
                var found = await (Task<HashSet<Guid>>)call.Invoke(null, new object[] { context, ids, cancellationToken })!;
                if (!ids.All(found.Contains)) throw new OperationNotAllowedException(OtherTenantMessage);
            }
        }

        private static async Task<HashSet<Guid>> ExistingIdsAsync<T>(MySqlDBContext context, HashSet<Guid> ids, CancellationToken cancellationToken)
            where T : BaseEntity =>
            (await context.Set<T>().AsNoTracking().Where(e => ids.Contains(e.Id)).Select(e => e.Id).ToListAsync(cancellationToken)).ToHashSet();
    }
}
