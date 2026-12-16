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

        /// <summary>The caller holds TIMESHEET.VIEW_ALL (set by the controller from the permission matrix).</summary>
        public bool ViewAllTeachers { get; set; }

        /// <summary>Without TIMESHEET.VIEW_ALL a caller only ever sees their own timesheets, whatever teacherId says.</summary>
        public override bool IsFullAccess => ViewAllTeachers;
    }
}
