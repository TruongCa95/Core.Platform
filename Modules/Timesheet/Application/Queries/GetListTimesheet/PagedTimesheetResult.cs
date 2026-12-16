using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Queries.GetListTimesheet
{
    public class PagedTimesheetResult
    {
        public List<TimesheetResult> Results { get; set; } = new List<TimesheetResult>();

        public int Page { get; set; }

        public int PageSize { get; set; }

        public int TotalCount { get; set; }

        public int TotalPages { get; set; }
    }
}
