using Domain.Entities.Approval;
using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Modules.Approval.Application.Services
{
    /// <inheritdoc />
    public sealed class ApprovalTaskFactory : IApprovalTaskFactory
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IApproverResolver _resolver;
        private readonly IApprovalNotifier _notifier;
        private readonly IApprovalAuditLog _audit;

        public ApprovalTaskFactory(IUnitOfWork unitOfWork, IApproverResolver resolver, IApprovalNotifier notifier, IApprovalAuditLog audit)
        {
            _unitOfWork = unitOfWork;
            _resolver = resolver;
            _notifier = notifier;
            _audit = audit;
        }

        public async Task<ApprovalTask> CreateAsync(ApprovalInstance instance, ApprovalLevel level, IReadOnlyList<Guid> involvedUnits, IReadOnlyCollection<Guid> earlierApprovers,
            Guid? actorUserId, CancellationToken cancellationToken = default)
        {
            var task = new ApprovalTask
            {
                InstanceId = instance.Id, StepKey = level.StepKey, LevelOrder = level.Order, LevelLabel = level.Label, Status = ApprovalTaskStatus.Pending
            };
            await _unitOfWork.ApprovalTasks.AddAsync(task);
            await ApplyAsync(instance, task, level, involvedUnits, earlierApprovers, actorUserId, Array.Empty<ApprovalTaskCandidate>(), "-", wasBlocked: false, cancellationToken);
            return task;
        }

        public async Task ResolveAgainAsync(ApprovalInstance instance, ApprovalTask task, ApprovalLevel level, IReadOnlyList<Guid> involvedUnits,
            IReadOnlyCollection<Guid> earlierApprovers, Guid? actorUserId, string removedReason, CancellationToken cancellationToken = default)
        {
            var current = await _unitOfWork.ApprovalTaskCandidates.GetListByCondition(c => c.TaskId == task.Id && c.IsCurrent).ToListAsync(cancellationToken);
            var wasBlocked = task.Status == ApprovalTaskStatus.NeedsAssignment;
            task.Version++;
            task.UpdatedDate = DateTime.UtcNow;
            await ApplyAsync(instance, task, level, involvedUnits, earlierApprovers, actorUserId, current, removedReason, wasBlocked, cancellationToken);
        }

        private async Task ApplyAsync(ApprovalInstance instance, ApprovalTask task, ApprovalLevel level, IReadOnlyList<Guid> units, IReadOnlyCollection<Guid> earlierApprovers,
            Guid? actorUserId, IReadOnlyList<ApprovalTaskCandidate> current, string removedReason, bool wasBlocked, CancellationToken cancellationToken)
        {
            var resolution = await _resolver.ResolveAsync(level, units, instance.SubjectUserId, instance.SubmittedByUserId, earlierApprovers, cancellationToken);
            var now = DateTime.UtcNow;
            task.ResolutionSnapshot = resolution.SnapshotJson;
            task.AssigneeUserId = resolution.Assignee;
            task.NeedsAssignmentReason = resolution.NeedsAssignmentReason;
            task.Status = resolution.NeedsAssignment ? ApprovalTaskStatus.NeedsAssignment : ApprovalTaskStatus.Pending;
            instance.Status = resolution.NeedsAssignment ? ApprovalInstanceStatus.NeedsAssignment : ApprovalInstanceStatus.InProgress;

            var keep = resolution.Candidates.ToHashSet();
            foreach (var candidate in current.Where(c => !keep.Contains(c.UserId)))
            {
                candidate.IsCurrent = false;
                candidate.RemovedAt = now;
                candidate.RemovedReason = removedReason;
                candidate.RemovedByUserId = actorUserId;
            }

            var kept = current.Where(c => keep.Contains(c.UserId)).ToList();
            var stay = kept.Select(c => c.UserId).ToHashSet();
            var added = resolution.Candidates.Where(u => !stay.Contains(u))
                .Select(u => new ApprovalTaskCandidate { TaskId = task.Id, UserId = u, IsCurrent = true, AddedAt = now, AddedByUserId = null }).ToList();
            if (added.Count > 0) await _unitOfWork.ApprovalTaskCandidates.AddRangeAsync(added);

            if (resolution.NeedsAssignment)
            {
                if (wasBlocked) return;
                var from = ApprovalInstanceStatus.InProgress;
                await _unitOfWork.ApprovalActions.AddAsync(new ApprovalAction
                {
                    InstanceId = instance.Id, TaskId = task.Id, Kind = ApprovalActionKind.Blocked, ActorUserId = actorUserId, FromStatus = from,
                    ToStatus = ApprovalInstanceStatus.NeedsAssignment, Reason = resolution.NeedsAssignmentReason, DefinitionVersionId = instance.DefinitionVersionId,
                    IdempotencyKey = "B:" + Guid.NewGuid().ToString("N"), OccurredAt = now
                });
                await _audit.RecordInstanceAsync(instance, ApprovalAuditActions.Blocked, task.LevelLabel, from, ApprovalInstanceStatus.NeedsAssignment,
                    resolution.NeedsAssignmentReason, cancellationToken);
                await _notifier.NotifyNeedsAssignmentAsync(instance, task, cancellationToken);
                return;
            }

            await _notifier.NotifyTaskAssignedAsync(instance, task, kept.Concat(added).ToList(), actorUserId, cancellationToken);
        }
    }
}
