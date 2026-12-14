using Domain.Enums;

namespace Modules.Timesheet.Application.Services
{
    /// <summary>
    /// The month-closing rules as pure functions: a month is locked by the admin; teachers then review it and
    /// submit it; the admin finalizes or reopens it. Admins are never locked out.
    /// </summary>
    public static class TimesheetLockRules
    {
        /// <summary>Whether the caller may create, change or delete timesheets of the month.</summary>
        public static bool CanEdit(bool isPrivileged, bool periodLocked, TimesheetSubmissionStatus? status) =>
            isPrivileged || !periodLocked || status == TimesheetSubmissionStatus.Reopened;

        /// <summary>A teacher can submit once the month is locked, until it has been handed in (or closed).</summary>
        public static bool CanSubmit(bool periodLocked, TimesheetSubmissionStatus? status) =>
            periodLocked && (status == null || status == TimesheetSubmissionStatus.Reopened);
    }
}
