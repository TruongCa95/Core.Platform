using Domain.Entities;

namespace Domain.Entities.TimeSheet
{
    /// <summary>
    /// Locking rule for one month. The admin decides when a month is locked for teachers, so the moment is
    /// data rather than a fixed day of the month. A month with no row (or no <see cref="LockAt"/>) is open.
    /// </summary>
    public class TimesheetPeriod : BaseEntity
    {
        public int Year { get; set; }

        public int Month { get; set; }

        /// <summary>UTC moment from which teachers can no longer change the month. Null means "not locked".</summary>
        public DateTime? LockAt { get; set; }

        public bool IsLocked(DateTime utcNow) => LockAt.HasValue && LockAt.Value <= utcNow;
    }
}
