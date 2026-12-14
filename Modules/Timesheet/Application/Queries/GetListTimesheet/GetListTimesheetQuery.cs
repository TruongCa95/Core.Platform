using BuildingBlocks.Models;
using MediatR;

namespace Modules.Timesheet.Application.Queries.GetListTimesheet
{
    public class GetListTimesheetQuery : UserContextQuery<PagedTimesheetResult>
    {
        public string? Month { get; set; }

        public int? Year { get; set; }

        public Guid? SelectedTeacherId { get; set; }

        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 20;
    }
}
