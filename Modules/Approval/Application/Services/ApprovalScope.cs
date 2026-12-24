using Domain.Entities.Approval;
using Domain.Enums;

namespace Modules.Approval.Application.Services
{
    /// <summary>Which unit(s) the approvers of a level must be eligible in, for a request with the given involved units.</summary>
    public static class ApprovalScope
    {
        /// <summary>
        /// The units to check; a null element means tenant-wide. Null result: the scope cannot be known yet (a RequestUnit
        /// level while the request has no unit), so the task needs a manual unit.
        /// </summary>
        public static IReadOnlyList<Guid?>? Units(ApprovalLevel level, IReadOnlyCollection<Guid> involvedUnits)
        {
            switch (level.ScopePolicy)
            {
                case ApprovalScopePolicy.Tenant:
                    return new Guid?[] { null };
                case ApprovalScopePolicy.SpecificUnit:
                    return level.ScopeOrgUnitId is { } unit ? new Guid?[] { unit } : null;
                default:
                    return involvedUnits.Count == 0 ? null : involvedUnits.Distinct().Select(u => (Guid?)u).ToList();
            }
        }

        /// <summary>SpecificUser levels may name an administrator explicitly; every other mode never counts the ADMIN role.</summary>
        public static bool IncludeAdministrators(ApprovalLevel level) => level.AssignmentMode == ApprovalAssignmentMode.SpecificUser;
    }
}
