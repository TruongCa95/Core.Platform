using Modules.Timesheet.Application.Commands.ReopenTimesheetMonth;
using MediatR;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;

namespace Modules.Timesheet.Application.Validators
{
    public class ReopenTimesheetMonthCommandValidator : TimesheetMonthValidator<ReopenTimesheetMonthCommand> { }
}
