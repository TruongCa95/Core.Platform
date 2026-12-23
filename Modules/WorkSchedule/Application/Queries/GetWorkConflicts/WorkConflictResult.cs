namespace Modules.WorkSchedule.Application.Queries.GetWorkConflicts
{
    /// <summary>A work session that overlaps a teaching session of the same person. Times are "HH:mm" (work in the shift's zone, teaching in Vietnam time).</summary>
    public sealed record WorkConflictResult(
        string WorkSourceKey, DateTime WorkDate, Guid EmployeeId, string EmployeeName, string ShiftName, string WorkStartTime, string WorkEndTime, Guid OrgUnitId,
        Guid TeachingScheduleId, string ClassName, DateTime TeachingDate, string TeachingStartTime, string TeachingEndTime,
        DateTime OverlapStartUtc, DateTime OverlapEndUtc, int OverlapMinutes);
}
