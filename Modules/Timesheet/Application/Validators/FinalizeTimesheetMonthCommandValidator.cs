using Modules.Timesheet.Application.Commands.FinalizeTimesheetMonth;
using MediatR;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;

namespace Modules.Timesheet.Application.Validators
{
    public class FinalizeTimesheetMonthCommandValidator : TimesheetMonthValidator<FinalizeTimesheetMonthCommand> { }
}
