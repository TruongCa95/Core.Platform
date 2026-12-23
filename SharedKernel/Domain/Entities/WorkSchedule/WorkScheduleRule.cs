using Domain.Enums;

namespace Domain.Entities.WorkSchedule
{
    /// <summary>
    /// "This person works this shift on these weekdays, here, as this position, between two dates." Its sessions are
    /// not stored: they are computed when a period is read, with the exceptions of <see cref="WorkScheduleEntry"/>
    /// laid over them. The shift's name and hours are copied here when the rule is made.
    /// </summary>
    public class WorkScheduleRule : BaseEntity
    {
        public Guid EmployeeId { get; set; }

        /// <summary>The shift the rule was made from (null if that shift is gone); the hours below are what counts.</summary>
        public Guid? WorkShiftId { get; set; }

        public string ShiftName { get; set; } = string.Empty;

        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }

        public int BreakMinutes { get; set; }

        public string TimeZoneId { get; set; } = string.Empty;

        /// <summary>The unit the work is done in (Auth service id, no foreign key).</summary>
        public Guid OrgUnitId { get; set; }

        public Guid PositionId { get; set; }

        public WorkDays DaysOfWeek { get; set; }

        public DateTime EffectiveFrom { get; set; }

        /// <summary>The last day the rule applies, or null while it lasts.</summary>
        public DateTime? EffectiveTo { get; set; }

        public string? Note { get; set; }

        /// <summary>Raised on every change; two people editing the same rule cannot both win.</summary>
        public int Version { get; set; } = 1;

        public bool Covers(DateTime day) =>
            IsActive && EffectiveFrom.Date <= day.Date && (EffectiveTo == null || EffectiveTo.Value.Date >= day.Date);

        /// <summary>Whether the rule makes a session on <paramref name="day"/>: inside its dates, on a chosen weekday.</summary>
        public bool RunsOn(DateTime day) => Covers(day) && DaysOfWeek.HasFlag(WorkDaysExtensions.Of(day.DayOfWeek));

        /// <summary>The first day from <paramref name="from"/> on that the rule makes a session, looking one week ahead; null if none.</summary>
        public DateTime? FirstSessionFrom(DateTime from)
        {
            var start = from.Date > EffectiveFrom.Date ? from.Date : EffectiveFrom.Date;
            for (var day = start; day < start.AddDays(7); day = day.AddDays(1))
                if (RunsOn(day)) return day;
            return null;
        }
    }
}
