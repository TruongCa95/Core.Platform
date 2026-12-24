namespace Modules.Approval.Contracts
{
    /// <summary>The adapter's answer right before the business change is applied. A refusal is a business outcome, not an exception.</summary>
    public sealed record ApprovalApplyCheck(bool IsOk, string? Reason = null)
    {
        public static ApprovalApplyCheck Ok { get; } = new(true);

        /// <summary>Refused; <paramref name="reason"/> is a Vietnamese sentence (kept on the history line, at most 500 characters).</summary>
        public static ApprovalApplyCheck Refused(string reason) => new(false, reason);
    }
}
