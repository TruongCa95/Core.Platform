

namespace Modules.Timesheet.Contracts
{
    /// <summary>Whether a month is locked and what the caller may do with it.</summary>
    /// <param name="IsAdmin">The caller reviews submissions (sees the closing tools instead of "Submitted").</param>
    public sealed record MonthStatusDto(
        int Year, int Month, DateTime? LockAt, bool IsLocked, bool IsAdmin,
        string? MyStatus, bool CanEdit, bool CanSubmit);
}
