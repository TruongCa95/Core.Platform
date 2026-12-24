using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Entities.Approval;
using Domain.Enums;
using Modules.Approval.Application.Messages;
using Modules.Approval.Contracts;

namespace Modules.Approval.Application.Services
{
    /// <inheritdoc />
    public sealed class ApprovalPublishValidator : IApprovalPublishValidator
    {
        public const int MaxUsersPerLevel = 10;
        public const int MaxPoolCap = 50;

        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;
        private readonly IApprovalEligibility _eligibility;
        private readonly IApprovalSimulator _simulator;
        private readonly IReadOnlyCollection<string> _resolverCodes;

        public ApprovalPublishValidator(IUserDirectory directory, ITenantContext tenant, IApprovalEligibility eligibility, IApprovalSimulator simulator,
            IEnumerable<IOrganizationalResolver> resolvers)
        {
            _directory = directory;
            _tenant = tenant;
            _eligibility = eligibility;
            _simulator = simulator;
            _resolverCodes = resolvers.Select(r => r.Code).ToList();
        }

        public async Task<ApprovalPublishReport> ValidateAsync(IApprovalProcess process, Guid? definitionUnitId, ApprovalDefinitionVersion version, IReadOnlyList<ApprovalLevel> levels,
            IReadOnlyList<ApprovalSimulationSample> samples, CancellationToken cancellationToken = default)
        {
            var errors = new List<string>();
            var tenantId = _tenant.TenantId ?? string.Empty;
            if (levels.Count == 0) errors.Add(ApprovalMessages.PublishNoLevels);
            var ordered = levels.OrderBy(l => l.Order).ToList();
            if (ordered.Select(l => l.Order).Distinct().Count() != ordered.Count || ordered.Select((l, i) => l.Order == i + 1).Any(ok => !ok)) errors.Add(ApprovalMessages.PublishOrderGaps);
            if (ordered.Select(l => l.StepKey).Distinct().Count() != ordered.Count) errors.Add(ApprovalMessages.PublishDuplicateStepKey);

            if (version.AllowOnBehalf)
            {
                var codes = ApprovalLists.Split(version.OnBehalfReasonCodes);
                if (!process.AllowOnBehalf) errors.Add(ApprovalMessages.PublishOnBehalfUnsupported);
                else if (codes.Count == 0 || codes.Any(c => !process.OnBehalfReasonCodes.Contains(c))) errors.Add(ApprovalMessages.PublishOnBehalfReasons);
            }
            if (!version.AllowSelfSubmit && !version.AllowOnBehalf) errors.Add(ApprovalMessages.PublishNobodyCanSubmit);
            if (definitionUnitId != null && !process.AllowUnitOverride) errors.Add(ApprovalMessages.PublishUnitOverrideUnsupported);

            var roles = ordered.Any(l => l.AssignmentMode == ApprovalAssignmentMode.ScopedRole)
                ? (await _directory.GetRolesAsync(tenantId, cancellationToken)).Select(r => r.Code).ToHashSet(StringComparer.Ordinal) : new HashSet<string>();
            var units = ordered.Any(l => l.ScopePolicy == ApprovalScopePolicy.SpecificUnit)
                ? (await _directory.GetOrgUnitsAsync(tenantId, cancellationToken)).ToDictionary(u => u.Id) : new Dictionary<Guid, DirectoryOrgUnit>();
            var soleUsers = new Dictionary<Guid, int>();

            foreach (var level in ordered)
            {
                var label = string.IsNullOrWhiteSpace(level.Label) ? level.Order.ToString() : level.Label;
                string Say(string text) => string.Format(ApprovalMessages.PublishLevelPrefix, label, text);
                if (string.IsNullOrWhiteSpace(level.Label) || level.Label.Length > 100) errors.Add(Say(ApprovalMessages.PublishLabelInvalid));
                if (!process.AllowedScopePolicies.Contains(level.ScopePolicy)) errors.Add(Say(ApprovalMessages.PublishScopeNotAllowed));
                if (level.ScopePolicy == ApprovalScopePolicy.SpecificUnit && (level.ScopeOrgUnitId is not { } unit || !units.TryGetValue(unit, out var found) || !found.IsActive))
                    errors.Add(Say(ApprovalMessages.PublishUnitInactive));
                if (level.PoolCap < 1 || level.PoolCap > MaxPoolCap) errors.Add(Say(string.Format(ApprovalMessages.PublishPoolCapRange, MaxPoolCap)));
                if (level.TieBreak == ApprovalTieBreak.ConfiguredOrder && level.AssignmentMode != ApprovalAssignmentMode.SpecificUser) errors.Add(Say(ApprovalMessages.PublishTieBreakNeedsUsers));

                switch (level.AssignmentMode)
                {
                    case ApprovalAssignmentMode.SpecificUser:
                    {
                        var users = ApprovalLists.SplitGuids(level.UserIds);
                        if (users.Count == 0 || users.Count > MaxUsersPerLevel || users.Distinct().Count() != users.Count) { errors.Add(Say(string.Format(ApprovalMessages.PublishUsersRange, MaxUsersPerLevel))); break; }
                        var known = (await _directory.GetByIdsAsync(tenantId, users, cancellationToken)).Select(u => u.Id).ToHashSet();
                        if (users.Any(u => !known.Contains(u))) { errors.Add(Say(ApprovalMessages.PublishUserUnknown)); break; }
                        if (level.SelectionPolicy == ApprovalSelectionPolicy.CandidatePoolAnyOne && users.Count > level.PoolCap) errors.Add(Say(ApprovalMessages.PublishPoolAboveCap));
                        // Statically checkable scopes only; a request-unit level is judged by the simulation.
                        if (level.ScopePolicy != ApprovalScopePolicy.RequestUnit)
                        {
                            var scope = ApprovalScope.Units(level, Array.Empty<Guid>());
                            if (scope != null)
                            {
                                var eligible = await _eligibility.EligibleInAllAsync(scope, true, cancellationToken);
                                if (users.Any(u => !eligible.Contains(u))) errors.Add(Say(ApprovalMessages.PublishUserNotEligible));
                            }
                        }
                        if (users.Count == 1) soleUsers[users[0]] = soleUsers.GetValueOrDefault(users[0]) + 1;
                        break;
                    }
                    case ApprovalAssignmentMode.ScopedRole:
                    {
                        var codes = ApprovalLists.Split(level.RoleCodes);
                        if (codes.Count == 0) errors.Add(Say(ApprovalMessages.PublishRolesRequired));
                        else if (codes.Any(c => !roles.Contains(c))) errors.Add(Say(ApprovalMessages.PublishRoleUnknown));
                        break;
                    }
                    default:
                        if (level.ResolverCode == null || !_resolverCodes.Contains(level.ResolverCode)) errors.Add(Say(ApprovalMessages.PublishResolverUnknown));
                        break;
                }
            }
            // One person, one level: the same single configured user at two levels can never both approve.
            if (soleUsers.Any(p => p.Value > 1)) errors.Add(ApprovalMessages.PublishSameSoleUser);

            var warnings = new List<string>();
            if (errors.Count == 0)
            {
                foreach (var sample in samples)
                    foreach (var level in await _simulator.SimulateAsync(ordered, sample, cancellationToken))
                        if (level.Outcome == "NeedsAssignment") warnings.Add(string.Format(ApprovalMessages.PublishSampleBlocked, level.Label, level.Reason));
            }
            return new ApprovalPublishReport(errors, warnings.Distinct().ToList());
        }
    }
}
