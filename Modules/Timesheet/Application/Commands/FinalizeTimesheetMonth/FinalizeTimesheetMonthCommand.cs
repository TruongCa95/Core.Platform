using MediatR;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;

namespace Modules.Timesheet.Application.Commands.FinalizeTimesheetMonth
{
    /// <summary>Admin: closes the month for a teacher ("chốt công"); the payroll approvers are told it is ready.</summary>
    public class FinalizeTimesheetMonthCommand : IRequest<bool>, ITimesheetMonthRequest
    {
        public Guid TeacherId { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
    }
}
