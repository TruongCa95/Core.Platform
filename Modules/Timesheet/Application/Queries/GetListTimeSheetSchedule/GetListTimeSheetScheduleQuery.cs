using BuildingBlocks.Models;

namespace Modules.Timesheet.Application.Queries.GetListTimeSheetSchedule
{
    public class GetListTimeSheetScheduleQuery : UserContextQuery<List<GetListTimeSheetScheduleQueryResult>>
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public Guid? SelectedTeacherId { get; set; }
        public Guid? ClassroomId { get; set; }
    }
}
