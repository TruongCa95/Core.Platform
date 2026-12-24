namespace Modules.Approval.Contracts
{
    /// <summary>A business record that has an active request (so it must not move on, e.g. be paid).</summary>
    public sealed record ApprovalHold(string BusinessKey, Guid? SubjectUserId);
}
