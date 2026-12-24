namespace Modules.Timesheet.Contracts
{
    /// <summary>
    /// Where the caller's own month stands in the approval flow (only present once a request exists).
    /// </summary>
    /// <param name="Status">InProgress, NeedsAssignment, ApplyFailed, Approved, Rejected, Cancelled or Invalidated.</param>
    /// <param name="LevelCount">Levels of the flow the request follows.</param>
    /// <param name="CurrentLevelOrder">The level now waiting, if any.</param>
    /// <param name="CurrentLevelLabel">Its label, if any.</param>
    /// <param name="EndReason">Why a rejected or cancelled request ended.</param>
    public sealed record MonthApprovalDto(
        string Status, int LevelCount, int? CurrentLevelOrder, string? CurrentLevelLabel, string? EndReason, bool SubmittedOnBehalf);
}
