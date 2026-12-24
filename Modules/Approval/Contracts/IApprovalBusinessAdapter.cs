namespace Modules.Approval.Contracts
{
    /// <summary>
    /// The port the approval engine calls to reach business behavior; the module that owns the process implements it
    /// (in <c>Application/Services</c>) and registers it in its <c>Add&lt;Module&gt;Module()</c>. Methods that change
    /// something only stage the change in the request's unit of work and must never call <c>CompleteAsync</c>.
    /// </summary>
    public interface IApprovalBusinessAdapter
    {
        string ProcessType { get; }

        /// <summary>Applies the business rules of submitting and returns who the request is about and where it belongs. Throws to refuse.</summary>
        Task<ApprovalSubject> ValidateSubmissionAsync(ApprovalSubmitContext context, CancellationToken cancellationToken = default);

        /// <summary>A safe summary (no money) and a revision token of the record's current state.</summary>
        Task<ApprovalSnapshot> BuildSafeSnapshotAsync(ApprovalSubject subject, CancellationToken cancellationToken = default);

        /// <summary>May the current user see the record's detail (beyond being a candidate)?</summary>
        Task<bool> AuthorizeViewAsync(ApprovalSubject subject, CancellationToken cancellationToken = default);

        /// <summary>Re-checks the business state right before the change is applied (revision, payments, reopened).</summary>
        Task<ApprovalApplyCheck> ValidateBeforeCompletionAsync(ApprovalSubject subject, string revision, CancellationToken cancellationToken = default);

        /// <summary>Stages the business change of a fully approved request.</summary>
        Task HandleApprovedAsync(ApprovalOutcome outcome, CancellationToken cancellationToken = default);

        /// <summary>Stages the business change of a rejected (or cancelled, see <see cref="ApprovalOutcome.IsCancellation"/>) request.</summary>
        Task HandleRejectedAsync(ApprovalOutcome outcome, CancellationToken cancellationToken = default);

        /// <summary>Seam for a later "changes requested" state; in V1 it behaves like <see cref="HandleRejectedAsync"/>.</summary>
        Task HandleChangesRequestedAsync(ApprovalOutcome outcome, CancellationToken cancellationToken = default);

        /// <summary>The page that opens the record. No confidential data.</summary>
        ApprovalBusinessLink GetSafeBusinessLink(ApprovalSubject subject);
    }
}
