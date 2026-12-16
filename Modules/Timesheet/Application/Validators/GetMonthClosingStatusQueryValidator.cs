using Modules.Timesheet.Application.Queries.GetMonthClosingStatus;
using MediatR;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Validators
{
    public class GetMonthClosingStatusQueryValidator : TimesheetMonthValidator<GetMonthClosingStatusQuery> { }
}
