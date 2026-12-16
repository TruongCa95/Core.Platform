using Domain.Enums;

namespace Modules.Timesheet.Application.Services
{
    /// <summary>
    /// The month-closing rules as pure functions. The admin sets the closing date (LockAt) of a month; from then
    /// teachers review their timesheets, fix them and submit, up to that date. Once a teacher has submitted, the month
    /// is closed for them; at the closing date it closes for everyone. The admin then finalizes or reopens it.
    /// Admins are never locked out.
    /// </summary>
    public static class TimesheetLockRules
    {
        /// <summary>
        /// Whether the caller may create, change or delete timesheets of the month: while it is open and not yet
        /// handed in, or after the admin reopened it.
        /// </summary>
        public static bool CanEdit(bool isPrivileged, bool periodLocked, TimesheetSubmissionStatus? status) =>
            isPrivileged
            || status == TimesheetSubmissionStatus.Reopened
            || (!periodLocked && status is not (TimesheetSubmissionStatus.Submitted or TimesheetSubmissionStatus.Finalized));

        /// <summary>
        /// A teacher can submit once the admin has set the month's closing date, before or after it, until the month
        /// has been handed in (or finalized). A reopened month can be submitted again.
        /// </summary>
        public static bool CanSubmit(bool closingDateSet, TimesheetSubmissionStatus? status) =>
            closingDateSet && (status == null || status == TimesheetSubmissionStatus.Reopened);
    }
}
