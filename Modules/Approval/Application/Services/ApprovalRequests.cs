using Domain.Entities.Approval;
using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Contracts;

namespace Modules.Approval.Application.Services
{
    /// <summary>The port the owning modules call (see <see cref="IApprovalRequests"/>); delegates to the engine and reads instances.</summary>
    public sealed class ApprovalRequests : IApprovalRequests
    {
        private static readonly ApprovalInstanceStatus[] Active =
            { ApprovalInstanceStatus.InProgress, ApprovalInstanceStatus.NeedsAssignment, ApprovalInstanceStatus.ApplyFailed };

        private readonly IUnitOfWork _unitOfWork;
        private readonly IApprovalRuntime _runtime;
        private readonly IApprovalModeResolver _modes;
        private readonly IApprovalShadowRecorder _shadow;

        public ApprovalRequests(IUnitOfWork unitOfWork, IApprovalRuntime runtime, IApprovalModeResolver modes, IApprovalShadowRecorder shadow)
        {
            _unitOfWork = unitOfWork;
            _runtime = runtime;
            _modes = modes;
            _shadow = shadow;
        }

        public Task<ApprovalMode> GetModeAsync(string processType, IReadOnlyCollection<Guid> orgUnitIds, int year, int month, CancellationToken cancellationToken = default) =>
            _modes.GetModeAsync(processType, orgUnitIds, year, month, cancellationToken);

        public async Task<bool> IsEnabledAsync(string processType, IReadOnlyCollection<Guid> orgUnitIds, int year, int month, CancellationToken cancellationToken = default) =>
            await GetModeAsync(processType, orgUnitIds, year, month, cancellationToken) == ApprovalMode.Enforce;

        public Task<ApprovalStartResult> StartAsync(ApprovalSubmitContext context, string idempotencyKey, CancellationToken cancellationToken = default) =>
            _runtime.StartAsync(context, idempotencyKey, cancellationToken);

        public async Task<ApprovalActiveInstance?> GetActiveAsync(string processType, string businessKey, CancellationToken cancellationToken = default)
        {
            var key = $"{processType}|{businessKey}";
            var row = await _unitOfWork.ApprovalInstances.GetAll().FirstOrDefaultAsync(i => i.ActiveKey == key, cancellationToken);
            return row == null ? null : Map(row);
        }

        public async Task<ApprovalActiveInstance?> GetLatestAsync(string processType, string businessKey, CancellationToken cancellationToken = default)
        {
            var row = await _unitOfWork.ApprovalInstances.GetAll().Where(i => i.ProcessType == processType && i.BusinessKey == businessKey)
                .OrderByDescending(i => i.AttemptNo).FirstOrDefaultAsync(cancellationToken);
            return row == null ? null : Map(row);
        }

        public Task<bool> CancelActiveAsync(string processType, string businessKey, string reason, CancellationToken cancellationToken = default) =>
            _runtime.CancelActiveAsync(processType, businessKey, reason, cancellationToken);

        public Task<bool> InvalidateApprovedAsync(string processType, string businessKey, string reason, CancellationToken cancellationToken = default) =>
            _runtime.InvalidateApprovedAsync(processType, businessKey, reason, cancellationToken);

        public async Task<IReadOnlyList<ApprovalHold>> GetHeldAsync(string processType, int year, int month, CancellationToken cancellationToken = default) =>
            (await _unitOfWork.ApprovalInstances.GetAll()
                .Where(i => i.ProcessType == processType && i.Year == year && i.Month == month && Active.Contains(i.Status))
                .Select(i => new { i.BusinessKey, i.SubjectUserId }).ToListAsync(cancellationToken))
            .Select(i => new ApprovalHold(i.BusinessKey, i.SubjectUserId)).ToList();

        public async Task<bool> IsFullyApprovedAsync(Guid instanceId, CancellationToken cancellationToken = default)
        {
            var instance = await _unitOfWork.ApprovalInstances.GetAll().FirstOrDefaultAsync(i => i.Id == instanceId, cancellationToken);
            if (instance == null || instance.Status != ApprovalInstanceStatus.Approved) return false;
            var levels = await _unitOfWork.ApprovalLevels.GetAll().Where(l => l.DefinitionVersionId == instance.DefinitionVersionId).CountAsync(cancellationToken);
            var approved = await _unitOfWork.ApprovalTasks.GetAll()
                .Where(t => t.InstanceId == instanceId && t.Status == ApprovalTaskStatus.Approved).Select(t => t.LevelOrder).Distinct().CountAsync(cancellationToken);
            return levels > 0 && approved == levels;
        }

        public async Task<IReadOnlyDictionary<string, ApprovalActiveInstance>> GetLatestDescribedAsync(
            string processType, IReadOnlyCollection<string> businessKeys, CancellationToken cancellationToken = default)
        {
            var keys = businessKeys.Distinct().ToList();
            if (keys.Count == 0) return new Dictionary<string, ApprovalActiveInstance>();

            var latest = (await _unitOfWork.ApprovalInstances.GetAll().Where(i => i.ProcessType == processType && keys.Contains(i.BusinessKey)).ToListAsync(cancellationToken))
                .GroupBy(i => i.BusinessKey).Select(g => g.OrderByDescending(i => i.AttemptNo).First()).ToList();
            if (latest.Count == 0) return new Dictionary<string, ApprovalActiveInstance>();

            var ids = latest.Select(i => i.Id).ToList();
            var versions = latest.Select(i => i.DefinitionVersionId).Distinct().ToList();
            var levelCounts = (await _unitOfWork.ApprovalLevels.GetAll().Where(l => versions.Contains(l.DefinitionVersionId)).Select(l => l.DefinitionVersionId).ToListAsync(cancellationToken))
                .GroupBy(v => v).ToDictionary(g => g.Key, g => g.Count());
            var open = (await _unitOfWork.ApprovalTasks.GetAll().Where(t => ids.Contains(t.InstanceId)
                    && (t.Status == ApprovalTaskStatus.Pending || t.Status == ApprovalTaskStatus.NeedsAssignment)).ToListAsync(cancellationToken))
                .GroupBy(t => t.InstanceId).ToDictionary(g => g.Key, g => g.OrderBy(t => t.LevelOrder).First());
            var endKinds = new[] { ApprovalActionKind.Rejected, ApprovalActionKind.RejectedBack, ApprovalActionKind.Cancelled };
            var reasons = (await _unitOfWork.ApprovalActions.GetAll().Where(a => ids.Contains(a.InstanceId) && endKinds.Contains(a.Kind)).ToListAsync(cancellationToken))
                .GroupBy(a => a.InstanceId).ToDictionary(g => g.Key, g => g.OrderByDescending(a => a.OccurredAt).First().Reason);

            return latest.ToDictionary(i => i.BusinessKey, i =>
            {
                open.TryGetValue(i.Id, out var task);
                var ended = i.Status is ApprovalInstanceStatus.Rejected or ApprovalInstanceStatus.Cancelled;
                return Map(i) with
                {
                    LevelCount = levelCounts.GetValueOrDefault(i.DefinitionVersionId), CurrentLevelOrder = task?.LevelOrder, CurrentLevelLabel = task?.LevelLabel,
                    EndReason = ended ? reasons.GetValueOrDefault(i.Id) : null, SubmittedOnBehalf = i.SubmittedOnBehalf
                };
            });
        }

        public Task<bool> RecordShadowAsync(string processType, ApprovalSubject subject, Guid actorUserId, CancellationToken cancellationToken = default) =>
            _shadow.RecordAsync(processType, subject, actorUserId, cancellationToken);

        private static ApprovalActiveInstance Map(ApprovalInstance i) => new(
            i.Id, i.ProcessType, i.BusinessKey, i.Status, i.AttemptNo, i.Year, i.Month, i.SubjectUserId, i.SubmittedByUserId, i.DefinitionVersionId,
            i.SnapshotRevision, i.OrgUnitId, i.UnitCount);
    }
}
