using Domain.Enums;

namespace Modules.WorkSchedule.Application.Services
{
    /// <summary>
    /// One session of the schedule as people see it: computed from a rule, or read from a stored exception or one-off
    /// shift. Local clock times are those of <see cref="TimeZoneId"/>; the UTC moments are exact.
    /// </summary>
    /// <param name="SourceKey">The slot's stable key; it does not change when hours or person change.</param>
    /// <param name="RuleId">The rule the session comes from; null for a one-off shift.</param>
    /// <param name="IsException">Stored, so it differs from its rule (changed, cancelled or taken over) or is a one-off.</param>
    /// <param name="WorkDate">The day it starts, in local time; it decides which month the session belongs to.</param>
    public sealed record WorkOccurrence(
        string SourceKey, Guid? RuleId, bool IsException, DateTime WorkDate, Guid EmployeeId, Guid? SubstitutedFromEmployeeId,
        Guid? WorkShiftId, string ShiftName, TimeSpan StartTime, TimeSpan EndTime, int BreakMinutes, string TimeZoneId,
        Guid OrgUnitId, Guid PositionId, WorkEntryStatus Status, string? CancelReason, string? Note,
        DateTime StartUtc, DateTime EndUtc, int PlannedMinutes)
    {
        public bool IsCancelled => Status == WorkEntryStatus.Cancelled;

        /// <summary>The shift ends on the day after it starts.</summary>
        public bool IsOvernight => EndTime <= StartTime;

        /// <summary>Whether the two sessions share any time (touching ends do not overlap).</summary>
        public bool Overlaps(DateTime startUtc, DateTime endUtc) => StartUtc < endUtc && startUtc < EndUtc;
    }
}
