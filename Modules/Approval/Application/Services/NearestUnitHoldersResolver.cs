using BuildingBlocks.Identity;
using BuildingBlocks.Models;

namespace Modules.Approval.Application.Services
{
    /// <summary>
    /// <c>NEAREST_UNIT_HOLDERS</c>: the eligible holders at the request unit, or else at the nearest ancestor unit that has
    /// any. It walks up only, never down or sideways, and never widens to the whole tenant. "At a unit" means holding the
    /// permission there or through an ancestor, tenant-wide holders excluded (they are not "in" the unit).
    /// </summary>
    public sealed class NearestUnitHoldersResolver : IOrganizationalResolver
    {
        public const string ResolverCode = "NEAREST_UNIT_HOLDERS";

        private readonly IApprovalEligibility _eligibility;
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;

        public NearestUnitHoldersResolver(IApprovalEligibility eligibility, IUserDirectory directory, ITenantContext tenant)
        {
            _eligibility = eligibility;
            _directory = directory;
            _tenant = tenant;
        }

        public string Code => ResolverCode;

        public async Task<IReadOnlyList<Guid>> ResolveAsync(Guid? orgUnitId, CancellationToken cancellationToken = default)
        {
            if (orgUnitId is not { } start)
                return (await _eligibility.HoldersAsync(null, false, cancellationToken)).Select(u => u.Id).OrderBy(id => id).ToList();

            var units = await _directory.GetOrgUnitsAsync(_tenant.TenantId ?? string.Empty, cancellationToken);
            var parents = units.ToDictionary(u => u.Id, u => u.ParentId);
            var tenantWide = (await _eligibility.HoldersAsync(null, false, cancellationToken)).Select(u => u.Id).ToHashSet();

            var seen = new HashSet<Guid>();
            Guid? current = start;
            while (current is { } unit && seen.Add(unit))
            {
                var here = (await _eligibility.HoldersAsync(unit, false, cancellationToken)).Select(u => u.Id).Where(id => !tenantWide.Contains(id)).OrderBy(id => id).ToList();
                if (here.Count > 0) return here;
                current = parents.TryGetValue(unit, out var parent) ? parent : null;
            }
            return Array.Empty<Guid>();
        }
    }
}
