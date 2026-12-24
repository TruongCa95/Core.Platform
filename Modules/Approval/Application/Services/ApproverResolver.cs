using System.Text.Json;
using BuildingBlocks.Identity;
using BuildingBlocks.Messages;
using BuildingBlocks.Models;
using Domain.Entities.Approval;
using Domain.Enums;

namespace Modules.Approval.Application.Services
{
    /// <inheritdoc />
    public sealed class ApproverResolver : IApproverResolver
    {
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;
        private readonly IApprovalEligibility _eligibility;
        private readonly IReadOnlyDictionary<string, IOrganizationalResolver> _resolvers;

        public ApproverResolver(IUserDirectory directory, ITenantContext tenant, IApprovalEligibility eligibility, IEnumerable<IOrganizationalResolver> resolvers)
        {
            _directory = directory;
            _tenant = tenant;
            _eligibility = eligibility;
            _resolvers = resolvers.ToDictionary(r => r.Code, StringComparer.Ordinal);
        }

        public async Task<ApprovalResolution> ResolveAsync(ApprovalLevel level, IReadOnlyList<Guid> involvedUnits, Guid? subjectUserId, Guid submitterUserId,
            IReadOnlyCollection<Guid> earlierApprovers, CancellationToken cancellationToken = default)
        {
            var scopeUnits = ApprovalScope.Units(level, involvedUnits);
            if (scopeUnits == null) return Blocked(level, involvedUnits, ApprovalNeedsAssignmentReasons.UnitUnresolved, Array.Empty<ApprovalExclusion>());

            var admins = ApprovalScope.IncludeAdministrators(level);
            var eligible = await _eligibility.EligibleInAllAsync(scopeUnits, admins, cancellationToken);
            var source = await SourceAsync(level, scopeUnits, cancellationToken);

            var excluded = new List<ApprovalExclusion>();
            var kept = new List<Guid>();
            foreach (var user in source)
            {
                if (!eligible.Contains(user))
                {
                    // Only a configured user is named; a role's holders who are not eligible are simply not candidates.
                    if (level.AssignmentMode == ApprovalAssignmentMode.SpecificUser) excluded.Add(new ApprovalExclusion(user, ApprovalExclusionReasons.NotEligible));
                    continue;
                }
                var duty = ApprovalSeparationOfDuties.Check(user, subjectUserId, submitterUserId, earlierApprovers);
                if (duty != null) excluded.Add(new ApprovalExclusion(user, duty));
                else kept.Add(user);
            }

            if (kept.Count == 0)
            {
                string reason;
                if (source.Count > 0 && excluded.Count > 0 && excluded.All(e => e.Reason != ApprovalExclusionReasons.NotEligible)) reason = ApprovalNeedsAssignmentReasons.AllExcludedBySoD;
                else if (scopeUnits.Count > 1 && eligible.Count == 0) reason = ApprovalNeedsAssignmentReasons.NoCandidateForAllUnits;
                else if (level.AssignmentMode == ApprovalAssignmentMode.SpecificUser && source.Count > 0) reason = ApprovalNeedsAssignmentReasons.AssigneeInactive;
                else if (scopeUnits.Count > 1) reason = ApprovalNeedsAssignmentReasons.NoCandidateForAllUnits;
                else reason = ApprovalNeedsAssignmentReasons.NoCandidate;
                return Blocked(level, involvedUnits, reason, excluded);
            }

            if (level.SelectionPolicy == ApprovalSelectionPolicy.CandidatePoolAnyOne)
            {
                if (kept.Count > Math.Max(1, level.PoolCap)) return Blocked(level, involvedUnits, ApprovalNeedsAssignmentReasons.PoolTooLarge, excluded);
                return Done(level, involvedUnits, kept, null, excluded);
            }

            if (kept.Count == 1) return Done(level, involvedUnits, kept, kept[0], excluded);
            if (level.TieBreak == ApprovalTieBreak.ConfiguredOrder && level.AssignmentMode == ApprovalAssignmentMode.SpecificUser)
                return Done(level, involvedUnits, new[] { kept[0] }, kept[0], excluded);
            return Blocked(level, involvedUnits, ApprovalNeedsAssignmentReasons.Ambiguous, excluded);
        }

        /// <summary>The people the level proposes, before eligibility and separation of duties (stable order).</summary>
        private async Task<IReadOnlyList<Guid>> SourceAsync(ApprovalLevel level, IReadOnlyList<Guid?> scopeUnits, CancellationToken cancellationToken)
        {
            switch (level.AssignmentMode)
            {
                case ApprovalAssignmentMode.SpecificUser:
                    return ApprovalLists.SplitGuids(level.UserIds).Distinct().ToList();

                case ApprovalAssignmentMode.ScopedRole:
                {
                    var roles = ApprovalLists.Split(level.RoleCodes);
                    if (roles.Count == 0) return Array.Empty<Guid>();
                    if (string.IsNullOrWhiteSpace(_tenant.TenantId)) throw new ArgumentException(SharedMessages.TenantUnknown);
                    HashSet<Guid>? holders = null;
                    foreach (var unit in scopeUnits)
                    {
                        // Role holders in the unit or an ancestor (or tenant-wide); never the whole tenant for a unit level.
                        var users = unit is { } id
                            ? await _directory.GetByRolesInUnitAsync(_tenant.TenantId, roles, id, cancellationToken)
                            : await _directory.GetByRolesAsync(_tenant.TenantId, roles, cancellationToken);
                        var ids = users.Select(u => u.Id).ToHashSet();
                        if (holders == null) holders = ids; else holders.IntersectWith(ids);
                    }
                    return (holders ?? new HashSet<Guid>()).OrderBy(id => id).ToList();
                }

                default:
                {
                    // An unknown resolver proposes nobody (publishing refuses such a level), so the task needs an assignment.
                    if (level.ResolverCode == null || !_resolvers.TryGetValue(level.ResolverCode, out var resolver)) return Array.Empty<Guid>();
                    HashSet<Guid>? found = null;
                    foreach (var unit in scopeUnits)
                    {
                        var ids = (await resolver.ResolveAsync(unit, cancellationToken)).ToHashSet();
                        if (found == null) found = ids; else found.IntersectWith(ids);
                    }
                    return (found ?? new HashSet<Guid>()).OrderBy(id => id).ToList();
                }
            }
        }

        private static ApprovalResolution Done(ApprovalLevel level, IReadOnlyList<Guid> units, IReadOnlyList<Guid> candidates, Guid? assignee, IReadOnlyList<ApprovalExclusion> excluded) =>
            new(candidates, assignee, null, excluded, Snapshot(level, units, candidates, assignee == null ? "Pool" : "Assigned", null, excluded));

        private static ApprovalResolution Blocked(ApprovalLevel level, IReadOnlyList<Guid> units, string reason, IReadOnlyList<ApprovalExclusion> excluded) =>
            new(Array.Empty<Guid>(), null, reason, excluded, Snapshot(level, units, Array.Empty<Guid>(), "NeedsAssignment", reason, excluded));

        private static string Snapshot(ApprovalLevel level, IReadOnlyList<Guid> units, IReadOnlyList<Guid> candidates, string outcome, string? reason, IReadOnlyList<ApprovalExclusion> excluded)
        {
            string Build(IEnumerable<ApprovalExclusion> shown) => JsonSerializer.Serialize(new
            {
                mode = level.AssignmentMode.ToString(), scope = level.ScopePolicy.ToString(), units, candidates, outcome, reason,
                excluded = shown.Select(e => new { u = e.UserId, r = e.Reason })
            });
            var json = Build(excluded);
            return json.Length <= 2000 ? json : Build(Array.Empty<ApprovalExclusion>());
        }
    }
}
