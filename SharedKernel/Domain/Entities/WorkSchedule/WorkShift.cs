namespace Domain.Entities.WorkSchedule
{
    /// <summary>
    /// A named, reusable shift of the tenant (data the tenant creates, never seeded). It is a template: a rule or a
    /// one-off shift copies its hours, so changing the shift later does not rewrite schedules already made.
    /// </summary>
    public class WorkShift : BaseEntity
    {
        /// <summary>Unique per tenant.</summary>
        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        /// <summary>Local clock time the shift starts (in <see cref="TimeZoneId"/>).</summary>
        public TimeSpan StartTime { get; set; }

        /// <summary>Local clock time it ends; equal to or before the start means the shift ends the next day.</summary>
        public TimeSpan EndTime { get; set; }

        /// <summary>Unpaid minutes inside the shift.</summary>
        public int BreakMinutes { get; set; }

        /// <summary>IANA (or system) time zone of the shift's clock times.</summary>
        public string TimeZoneId { get; set; } = string.Empty;

        /// <summary>A unit of the tenant (Auth service id, no foreign key); null = usable in every unit.</summary>
        public Guid? OrgUnitId { get; set; }

        public DateTime? ValidFrom { get; set; }

        public DateTime? ValidTo { get; set; }

        /// <summary>Whether the shift can be used on <paramref name="day"/> (active and inside its validity).</summary>
        public bool IsUsableOn(DateTime day) =>
            IsActive && (ValidFrom == null || ValidFrom.Value.Date <= day.Date) && (ValidTo == null || ValidTo.Value.Date >= day.Date);
    }
}
