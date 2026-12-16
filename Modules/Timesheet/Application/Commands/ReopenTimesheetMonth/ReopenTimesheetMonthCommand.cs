using MediatR;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;

namespace Modules.Timesheet.Application.Commands.ReopenTimesheetMonth
{
    /// <summary>Admin: lets a teacher edit the month again (refused once its pay has been approved).</summary>
    public class ReopenTimesheetMonthCommand : IRequest<bool>, ITimesheetMonthRequest
    {
        public Guid TeacherId { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
    }
}
