using Modules.Timesheet.Application.Queries.GetListTimesheetSubmission;
using MediatR;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Validators
{
    public class GetListTimesheetSubmissionQueryValidator : TimesheetMonthValidator<GetListTimesheetSubmissionQuery> { }
}
