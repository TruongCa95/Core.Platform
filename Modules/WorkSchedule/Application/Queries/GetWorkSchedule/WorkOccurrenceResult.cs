using Domain.Enums;

namespace Modules.WorkSchedule.Application.Queries.GetWorkSchedule
{
    /// <summary>One session of the schedule for the screen. Clock times are "HH:mm" in <see cref="TimeZoneId"/>; the UTC moments are exact.</summary>
    /// <param name="IsException">Stored: a one-off shift, or a session changed, cancelled or taken over.</param>
    /// <param name="Warnings">Why the session needs a look (the person left, or no longer holds the assignment).</param>
    public sealed record WorkOccurrenceResult(
        string SourceKey, Guid? RuleId, bool IsException, DateTime WorkDate,
        Guid EmployeeId, string EmployeeCode, string EmployeeName, Guid? SubstitutedFromEmployeeId, string? SubstitutedFromEmployeeName,
        Guid? WorkShiftId, string ShiftName, string StartTime, string EndTime, int BreakMinutes, string TimeZoneId, bool IsOvernight,
        Guid OrgUnitId, Guid PositionId, string PositionName, WorkEntryStatus Status, string? CancelReason, string? Note,
        DateTime StartUtc, DateTime EndUtc, int PlannedMinutes, IReadOnlyList<string> Warnings);
}
