using Domain.Entities.Approval;

namespace Modules.Approval.Application.Services
{
    /// <summary>Finds the exact people who may act on one level (doc 02 §3.3).</summary>
    public interface IApproverResolver
    {
        /// <param name="level">The pinned level (a draft level when simulating).</param>
        /// <param name="involvedUnits">The request's units; empty when not resolved yet.</param>
        /// <param name="subjectUserId">Never an approver.</param>
        /// <param name="submitterUserId">Never an approver of the attempt.</param>
        /// <param name="earlierApprovers">Who approved other levels of the attempt (one person, one level).</param>
        Task<ApprovalResolution> ResolveAsync(ApprovalLevel level, IReadOnlyList<Guid> involvedUnits, Guid? subjectUserId, Guid submitterUserId,
            IReadOnlyCollection<Guid> earlierApprovers, CancellationToken cancellationToken = default);
    }
}
