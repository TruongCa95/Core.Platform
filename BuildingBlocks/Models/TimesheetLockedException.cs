namespace BuildingBlocks.Models
{
    /// <summary>Raised when a user tries to change a timesheet of a month that is locked for them. Maps to HTTP 403.</summary>
    public class TimesheetLockedException : Exception
    {
        public TimesheetLockedException(string message) : base(message) { }
    }
}
