using MediatR;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Queries.GetListTimesheetSubmission
{
    /// <summary>Admin: every teacher with their submission state for the month.</summary>
    public class GetListTimesheetSubmissionQuery : IRequest<List<SubmissionRowDto>>, ITimesheetMonthRequest
    {
        public int Year { get; set; }
        public int Month { get; set; }
    }
}
