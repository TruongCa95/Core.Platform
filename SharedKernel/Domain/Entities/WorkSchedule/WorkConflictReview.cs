namespace Domain.Entities.WorkSchedule
{
    /// <summary>
    /// A manager has seen that a work session overlaps a teaching session and accepted it. Only hides the warning:
    /// it changes neither schedule nor any pay.
    /// </summary>
    public class WorkConflictReview : BaseEntity
    {
        public string WorkSourceKey { get; set; } = string.Empty;

        /// <summary>The teaching session (<c>TimeSheetSchedules</c> row of the Timesheet module; no foreign key).</summary>
        public Guid TeachingScheduleId { get; set; }

        public Guid OrgUnitId { get; set; }

        public string ReviewedBy { get; set; } = string.Empty;

        public DateTime ReviewedAtUtc { get; set; } = DateTime.UtcNow;

        public string? Note { get; set; }
    }
}
