namespace Modules.Timesheet.Application.Services
{
    /// <summary>Action codes this module writes to the audit trail (machine-readable; the wording is in the messages class).</summary>
    public static class TimesheetAuditActions
    {
        public const string Submitted = "MonthSubmitted";
        public const string Finalized = "MonthFinalized";
        public const string Reopened = "MonthReopened";
        public const string PeriodLockSet = "PeriodLockSet";
    }
}
