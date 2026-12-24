namespace Modules.Timesheet.Contracts
{
    /// <summary>Whether a month is locked and what the caller may do with it.</summary>
    /// <param name="IsAdmin">The caller reviews submissions (sees the closing tools instead of "Submitted").</param>
    /// <param name="Approval">The caller's own request in the approval flow; null when none (always so while the flow is off).</param>
    public sealed record MonthStatusDto(
        int Year, int Month, DateTime? LockAt, bool IsLocked, bool IsAdmin,
        string? MyStatus, bool CanEdit, bool CanSubmit, MonthApprovalDto? Approval = null);
}
