using Domain.Enums;

namespace Domain.Entities.WorkSchedule
{
    /// <summary>
    /// A stored session: either a one-off shift or an exception to a session a rule generates. Sessions that follow
    /// their rule exactly are never stored. The <see cref="SourceKey"/> names the slot of the schedule and stays the
    /// same when its hours or person change, so later phases can create expected attendance from it without duplicates.
    /// </summary>
    public class WorkScheduleEntry : BaseEntity
    {
        /// <summary>Stable key, unique per tenant: <c>WS:rule:{ruleId}:{yyyy-MM-dd}</c> or <c>WS:manual:{entryId}</c>.</summary>
        public string SourceKey { get; set; } = string.Empty;

        public WorkEntryOrigin Origin { get; set; }

        /// <summary>The rule an override belongs to; null for a one-off shift.</summary>
        public Guid? RuleId { get; set; }

        /// <summary>The day the session starts, in the shift's local time.</summary>
        public DateTime WorkDate { get; set; }

        public Guid EmployeeId { get; set; }

        /// <summary>Who the session was meant for when somebody else works it.</summary>
        public Guid? SubstitutedFromEmployeeId { get; set; }

        public Guid? WorkShiftId { get; set; }

        public string ShiftName { get; set; } = string.Empty;

        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }

        public int BreakMinutes { get; set; }

        public string TimeZoneId { get; set; } = string.Empty;

        public Guid OrgUnitId { get; set; }

        public Guid PositionId { get; set; }

        public WorkEntryStatus Status { get; set; } = WorkEntryStatus.Planned;

        public string? CancelReason { get; set; }

        public string? Note { get; set; }
    }
}
