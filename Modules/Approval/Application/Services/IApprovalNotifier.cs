using Domain.Entities.Approval;

namespace Modules.Approval.Application.Services
{
    /// <summary>
    /// The notices of the approval module: in the app only, only to the exact people concerned (never a role broadcast),
    /// staged in the request's unit of work. A notice goes out once per event row (<c>ApprovalTaskCandidates.NotifiedAt</c>
    /// for task notices, the unique action row for the others).
    /// </summary>
    public interface IApprovalNotifier
    {
        /// <summary>Tells each current candidate who has not been told yet (the actor excluded) and marks them told.</summary>
        Task NotifyTaskAssignedAsync(ApprovalInstance instance, ApprovalTask task, IReadOnlyCollection<ApprovalTaskCandidate> candidates, Guid? actorUserId,
            CancellationToken cancellationToken = default);

        /// <summary>The subject and the on-behalf submitter (when different) are told the request was rejected, with the reason.</summary>
        Task NotifyRejectedAsync(ApprovalInstance instance, string levelLabel, string reason, Guid? actorUserId, CancellationToken cancellationToken = default);

        /// <summary>The tenant-wide holders of TASK_MANAGE are told a task has no approver.</summary>
        Task NotifyNeedsAssignmentAsync(ApprovalInstance instance, ApprovalTask task, CancellationToken cancellationToken = default);

        /// <summary>The tenant-wide holders of TASK_MANAGE are told the final apply failed.</summary>
        Task NotifyApplyFailedAsync(ApprovalInstance instance, string? reason, CancellationToken cancellationToken = default);

        /// <summary>The subject is told somebody submitted for them.</summary>
        Task NotifySubmittedOnBehalfAsync(ApprovalInstance instance, CancellationToken cancellationToken = default);
    }
}
