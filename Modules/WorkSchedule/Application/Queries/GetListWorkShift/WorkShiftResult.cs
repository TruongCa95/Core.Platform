namespace Modules.WorkSchedule.Application.Queries.GetListWorkShift
{
    /// <param name="OrgUnitId">The unit that owns the shift; null = usable in every unit.</param>
    /// <param name="PlannedMinutes">Paid minutes of one session (length minus the break).</param>
    public sealed record WorkShiftResult(
        Guid Id, string Code, string Name, string StartTime, string EndTime, int BreakMinutes, string TimeZoneId, Guid? OrgUnitId,
        DateTime? ValidFrom, DateTime? ValidTo, bool IsActive, bool IsOvernight, int PlannedMinutes);
}
