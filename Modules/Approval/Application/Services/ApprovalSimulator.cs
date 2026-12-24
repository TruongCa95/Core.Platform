using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Entities.Approval;

namespace Modules.Approval.Application.Services
{
    /// <inheritdoc />
    public sealed class ApprovalSimulator : IApprovalSimulator
    {
        private readonly IApproverResolver _resolver;
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;

        public ApprovalSimulator(IApproverResolver resolver, IUserDirectory directory, ITenantContext tenant)
        {
            _resolver = resolver;
            _directory = directory;
            _tenant = tenant;
        }

        public async Task<IReadOnlyList<ApprovalSimulationLevel>> SimulateAsync(IReadOnlyList<ApprovalLevel> levels, ApprovalSimulationSample sample, CancellationToken cancellationToken = default)
        {
            var submitter = sample.SubmitterUserId ?? sample.SubjectUserId ?? Guid.Empty;
            var approvers = new List<Guid>();
            var raw = new List<(ApprovalLevel Level, ApprovalResolution Resolution)>();
            foreach (var level in levels.OrderBy(l => l.Order))
            {
                var resolution = await _resolver.ResolveAsync(level, sample.OrgUnitIds, sample.SubjectUserId, submitter, approvers, cancellationToken);
                raw.Add((level, resolution));
                // A single assignee is assumed to approve, so the next level excludes them (one person, one level).
                if (resolution.Assignee is { } assignee) approvers.Add(assignee);
            }

            var ids = raw.SelectMany(r => r.Resolution.Candidates.Concat(r.Resolution.Excluded.Select(e => e.UserId))).Distinct().ToList();
            var names = ids.Count == 0 ? new Dictionary<Guid, string>()
                : (await _directory.GetByIdsAsync(_tenant.TenantId ?? string.Empty, ids, cancellationToken)).ToDictionary(u => u.Id, u => u.DisplayName);

            return raw.Select(r => new ApprovalSimulationLevel
            {
                LevelOrder = r.Level.Order, Label = r.Level.Label,
                Outcome = r.Resolution.NeedsAssignment ? "NeedsAssignment" : r.Resolution.Assignee != null ? "Assigned" : "Pool",
                Reason = r.Resolution.NeedsAssignmentReason,
                Candidates = r.Resolution.Candidates.Select(c => new ApprovalSimulationUser { UserId = c, DisplayName = names.GetValueOrDefault(c) }).ToList(),
                Excluded = r.Resolution.Excluded.Select(e => new ApprovalSimulationUser { UserId = e.UserId, DisplayName = names.GetValueOrDefault(e.UserId), Reason = e.Reason }).ToList()
            }).ToList();
        }
    }
}
