namespace Modules.WorkSchedule.Application.Queries.GetListWorkRule
{
    /// <param name="DaysOfWeek">Bit mask: Monday 1, Tuesday 2, Wednesday 4, Thursday 8, Friday 16, Saturday 32, Sunday 64.</param>
    /// <param name="Version">Send it back when changing or ending the rule.</param>
    public sealed record WorkRuleResult(
        Guid Id, Guid EmployeeId, string EmployeeCode, string EmployeeName, Guid? WorkShiftId, string ShiftName, string StartTime, string EndTime,
        int BreakMinutes, string TimeZoneId, Guid OrgUnitId, Guid PositionId, string PositionName, int DaysOfWeek, DateTime EffectiveFrom,
        DateTime? EffectiveTo, string? Note, int Version);
}
