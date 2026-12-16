using MediatR;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Commands.SetTimesheetPeriodLock
{
    /// <summary>
    /// Admin: sets the month's closing date (the moment it locks for teachers), or clears it with a null LockAt.
    /// Teachers can submit from then on. Returns the month's status after the change.
    /// </summary>
    public class SetTimesheetPeriodLockCommand : IRequest<MonthStatusDto>, ITimesheetMonthRequest
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public DateTimeOffset? LockAt { get; set; }
        /// <summary>Tell the teachers (in the app and by email).</summary>
        public bool Notify { get; set; } = true;
    }
}
