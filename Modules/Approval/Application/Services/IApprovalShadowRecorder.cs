using Modules.Approval.Contracts;

namespace Modules.Approval.Application.Services
{
    /// <summary>
    /// Shadow mode (doc 08 §2.5): resolves who would approve level 1, read only, and stages one <c>ApprovalShadowRuns</c> row.
    /// No instance, task, notice or audit line is created, and a failure never reaches the caller's legacy path.
    /// </summary>
    public interface IApprovalShadowRecorder
    {
        /// <returns>True when a row was staged (the effective mode of the subject's units is Shadow).</returns>
        Task<bool> RecordAsync(string processType, ApprovalSubject subject, Guid actorUserId, CancellationToken cancellationToken = default);
    }
}
