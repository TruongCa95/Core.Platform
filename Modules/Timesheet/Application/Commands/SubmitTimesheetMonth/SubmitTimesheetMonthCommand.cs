using MediatR;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;

namespace Modules.Timesheet.Application.Commands.SubmitTimesheetMonth
{
    /// <summary>Teacher: hands the reviewed month to the admin; from then on the teacher can no longer edit it.</summary>
    public class SubmitTimesheetMonthCommand : IRequest<bool>, ITimesheetMonthRequest
    {
        public int Year { get; set; }
        public int Month { get; set; }
    }
}
