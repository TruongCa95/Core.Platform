using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Messages;
using BuildingBlocks.Models;
using Modules.Approval.Authorization;

namespace Modules.Approval.Application.Services
{
    /// <inheritdoc />
    public sealed class ApprovalEligibility : IApprovalEligibility
    {
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;
        private readonly Dictionary<(Guid? Unit, bool Admins), IReadOnlyList<DirectoryUser>> _cache = new();

        public ApprovalEligibility(IUserDirectory directory, ITenantContext tenant)
        {
            _directory = directory;
            _tenant = tenant;
        }

        public async Task<IReadOnlyList<DirectoryUser>> HoldersAsync(Guid? orgUnitId, bool includeAdministrators, CancellationToken cancellationToken = default)
        {
            if (_cache.TryGetValue((orgUnitId, includeAdministrators), out var cached)) return cached;
            if (string.IsNullOrWhiteSpace(_tenant.TenantId)) throw new ArgumentException(SharedMessages.TenantUnknown);
            // A null unit gives the permission matrix's tenant-wide holders only, so a unit-held permission never counts for a tenant level.
            var holders = await _directory.GetByPermissionAsync(_tenant.TenantId, ApprovalAuthorizationCatalog.TaskAct, includeAdministrators, orgUnitId, cancellationToken);
            return _cache[(orgUnitId, includeAdministrators)] = holders;
        }

        public async Task<IReadOnlySet<Guid>> EligibleInAllAsync(IReadOnlyList<Guid?> scopeUnits, bool includeAdministrators, CancellationToken cancellationToken = default)
        {
            HashSet<Guid>? result = null;
            foreach (var unit in scopeUnits)
            {
                var ids = (await HoldersAsync(unit, includeAdministrators, cancellationToken)).Select(u => u.Id).ToHashSet();
                if (result == null) result = ids;
                else result.IntersectWith(ids);
            }
            return result ?? new HashSet<Guid>();
        }

        public async Task<bool> IsEligibleAsync(Guid userId, IReadOnlyList<Guid?> scopeUnits, bool includeAdministrators, CancellationToken cancellationToken = default) =>
            scopeUnits.Count > 0 && (await EligibleInAllAsync(scopeUnits, includeAdministrators, cancellationToken)).Contains(userId);
    }
}
