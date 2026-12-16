using Modules.Timesheet.Application.Commands.SubmitTimesheetMonth;
using MediatR;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;

namespace Modules.Timesheet.Application.Validators
{
    public class SubmitTimesheetMonthCommandValidator : TimesheetMonthValidator<SubmitTimesheetMonthCommand> { }
}
