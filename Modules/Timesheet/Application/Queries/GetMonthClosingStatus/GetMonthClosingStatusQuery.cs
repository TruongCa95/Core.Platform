using MediatR;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Queries.GetMonthClosingStatus
{
    /// <summary>Whether the month is locked and what the caller may do with it.</summary>
    public class GetMonthClosingStatusQuery : IRequest<MonthStatusDto>, ITimesheetMonthRequest
    {
        public int Year { get; set; }
        public int Month { get; set; }
    }
}
