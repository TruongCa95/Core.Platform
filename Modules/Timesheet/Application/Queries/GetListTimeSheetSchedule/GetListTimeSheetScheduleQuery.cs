using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Models;
using Modules.Timesheet.Authorization;

namespace Modules.Timesheet.Application.Queries.GetListTimeSheetSchedule
{
    /// <summary>Weekly schedules; a caller holding TIMESHEET.SCHEDULE_VIEW in some units only sees those units' classes.</summary>
    public class GetListTimeSheetScheduleQuery : UserContextQuery<List<GetListTimeSheetScheduleQueryResult>>, IUnitScopedRequest
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public Guid? SelectedTeacherId { get; set; }
        public Guid? ClassroomId { get; set; }

        [JsonIgnore]
        public string ScopePermission => TimesheetAuthorizationCatalog.ScheduleView;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
