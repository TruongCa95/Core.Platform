using Modules.Approval.Contracts;

namespace Modules.Approval.Application.Services
{
    /// <summary>
    /// The engine: instances, tasks and the transitions of doc 03. Only stages changes; the caller (a command handler, or an
    /// adapter through <see cref="IApprovalRequests"/>) saves once.
    /// </summary>
    public interface IApprovalRuntime
    {
        Task<ApprovalStartResult> StartAsync(ApprovalSubmitContext context, string idempotencyKey, CancellationToken cancellationToken = default);

        Task<ApprovalRuntimeResult> ApproveAsync(Guid taskId, int taskVersion, string clientKey, CancellationToken cancellationToken = default);

        Task<ApprovalRuntimeResult> RejectAsync(Guid taskId, int taskVersion, string clientKey, string reason, CancellationToken cancellationToken = default);

        Task<ApprovalRuntimeResult> AssignAsync(Guid taskId, int taskVersion, Guid userId, string reason, CancellationToken cancellationToken = default);

        Task<ApprovalRuntimeResult> SetUnitsAsync(Guid instanceId, int instanceVersion, IReadOnlyList<Guid> orgUnitIds, string reason, CancellationToken cancellationToken = default);

        Task<ApprovalRuntimeResult> RetryApplyAsync(Guid instanceId, int instanceVersion, CancellationToken cancellationToken = default);

        Task<ApprovalRuntimeResult> RejectBackAsync(Guid instanceId, int instanceVersion, string reason, CancellationToken cancellationToken = default);

        /// <summary>An administrator cancels the active request; the adapter is told (the business record goes back).</summary>
        Task<ApprovalRuntimeResult> CancelAsync(Guid instanceId, int instanceVersion, string reason, CancellationToken cancellationToken = default);

        /// <summary>The business side ended the request; no adapter callback.</summary>
        Task<bool> CancelActiveAsync(string processType, string businessKey, string reason, CancellationToken cancellationToken = default);

        Task<bool> InvalidateApprovedAsync(string processType, string businessKey, string reason, CancellationToken cancellationToken = default);
    }
}
