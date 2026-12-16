using Modules.Timesheet.Application.Commands.SetTimesheetPeriodLock;
using MediatR;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Validators
{
    public class SetTimesheetPeriodLockCommandValidator : TimesheetMonthValidator<SetTimesheetPeriodLockCommand> { }
}
