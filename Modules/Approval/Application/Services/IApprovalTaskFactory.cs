using Domain.Entities.Approval;

namespace Modules.Approval.Application.Services
{
    /// <summary>Creates the task of a level and (re)applies a resolution to it: candidate rows, status, blocked history and notices.</summary>
    public interface IApprovalTaskFactory
    {
        /// <summary>Resolves the level and stages the task with its candidates; updates the instance status and tells the new candidates.</summary>
        Task<ApprovalTask> CreateAsync(ApprovalInstance instance, ApprovalLevel level, IReadOnlyList<Guid> involvedUnits, IReadOnlyCollection<Guid> earlierApprovers,
            Guid? actorUserId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Resolves the level again for an open task (after the units were set by hand). People who stay keep their rows (and are
        /// not told again); people who drop out lose access; new people are added and told.
        /// </summary>
        Task ResolveAgainAsync(ApprovalInstance instance, ApprovalTask task, ApprovalLevel level, IReadOnlyList<Guid> involvedUnits,
            IReadOnlyCollection<Guid> earlierApprovers, Guid? actorUserId, string removedReason, CancellationToken cancellationToken = default);
    }
}
