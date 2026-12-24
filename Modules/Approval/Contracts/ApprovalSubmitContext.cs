namespace Modules.Approval.Contracts
{
    /// <summary>What the caller of <see cref="IApprovalRequests.StartAsync"/> knows; the adapter turns it into an <see cref="ApprovalSubject"/>.</summary>
    /// <param name="ActorUserId">The real submitter (taken from the token by the caller).</param>
    /// <param name="SubjectUserId">The user the request is about; equals the actor for a self-submit.</param>
    /// <param name="OnBehalf">True when the actor submits for somebody else.</param>
    /// <param name="BusinessReference">Optional record id for processes whose subject is not a person-month.</param>
    public sealed record ApprovalSubmitContext(
        string ProcessType, Guid ActorUserId, Guid? SubjectUserId, int Year, int Month,
        bool OnBehalf = false, string? OnBehalfReasonCode = null, string? OnBehalfNote = null, string? BusinessReference = null);
}
