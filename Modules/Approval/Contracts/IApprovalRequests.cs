using Domain.Enums;

namespace Modules.Approval.Contracts
{
    /// <summary>
    /// What the owning module (the adapter's module) calls to run its process through approval. Every method that changes
    /// something only stages it in the caller's unit of work; the caller's single <c>CompleteAsync</c> saves both sides.
    /// </summary>
    public interface IApprovalRequests
    {
        /// <summary>
        /// The effective mode for the units, in a month: the lowest across them (Off &lt; Shadow &lt; Enforce); a unit without
        /// its own setting uses the tenant's; outside the enabled months, or without a registered process, it is Off.
        /// An empty list (units not resolved yet) uses the tenant's setting.
        /// </summary>
        Task<ApprovalMode> GetModeAsync(string processType, IReadOnlyCollection<Guid> orgUnitIds, int year, int month, CancellationToken cancellationToken = default);

        /// <summary>True when <see cref="GetModeAsync"/> is Enforce.</summary>
        Task<bool> IsEnabledAsync(string processType, IReadOnlyCollection<Guid> orgUnitIds, int year, int month, CancellationToken cancellationToken = default);

        /// <summary>
        /// Starts an attempt: the adapter validates and describes the record, the published binding is selected and pinned,
        /// and level 1 gets its task and notices. Refused (409) without a published binding, when the mode is not Enforce, or
        /// while another attempt of the record is active. The same <paramref name="idempotencyKey"/> returns the first result.
        /// </summary>
        Task<ApprovalStartResult> StartAsync(ApprovalSubmitContext context, string idempotencyKey, CancellationToken cancellationToken = default);

        /// <summary>The active attempt (InProgress, NeedsAssignment or ApplyFailed) of the record, or null.</summary>
        Task<ApprovalActiveInstance?> GetActiveAsync(string processType, string businessKey, CancellationToken cancellationToken = default);

        /// <summary>The newest attempt of the record whatever its state, or null.</summary>
        Task<ApprovalActiveInstance?> GetLatestAsync(string processType, string businessKey, CancellationToken cancellationToken = default);

        /// <summary>
        /// Ends the active attempt because the business side changed (e.g. an administrator reopened the month): tasks are
        /// closed, no adapter callback. Returns false when nothing was active.
        /// </summary>
        Task<bool> CancelActiveAsync(string processType, string businessKey, string reason, CancellationToken cancellationToken = default);

        /// <summary>An Approved attempt undone by a later business change becomes Invalidated. Returns false when there was none.</summary>
        Task<bool> InvalidateApprovedAsync(string processType, string businessKey, string reason, CancellationToken cancellationToken = default);

        /// <summary>The records of a month that have an active attempt (all attempts are made under Enforce): the payroll hold.</summary>
        Task<IReadOnlyList<ApprovalHold>> GetHeldAsync(string processType, int year, int month, CancellationToken cancellationToken = default);

        /// <summary>True when the attempt exists, is Approved, and every level of its pinned version has an Approve action (read from saved data).</summary>
        Task<bool> IsFullyApprovedAsync(Guid instanceId, CancellationToken cancellationToken = default);
        /// <summary>
        /// The newest attempt of each record (by business key) with its progress: pinned level count, the level now waiting and the reason a
        /// rejected or cancelled attempt ended. A few queries whatever the number of keys. Keys without an attempt are absent.
        /// </summary>
        Task<IReadOnlyDictionary<string, ApprovalActiveInstance>> GetLatestDescribedAsync(string processType, IReadOnlyCollection<string> businessKeys, CancellationToken cancellationToken = default);

        /// <summary>
        /// Shadow mode: stages one evidence row of what the flow would have done for the subject (who would get level 1, or why nobody). Read only
        /// towards the business: no instance, task, notice or audit line, and it never throws for a resolution problem. Returns false (nothing staged)
        /// unless the effective mode of the subject's units is Shadow.
        /// </summary>
        Task<bool> RecordShadowAsync(string processType, ApprovalSubject subject, Guid actorUserId, CancellationToken cancellationToken = default);
    }
}
