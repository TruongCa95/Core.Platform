using MediatR;

namespace Modules.Timesheet.Application.Commands.DeleteTimeSheetSchedule
{
    public class DeleteTimeSheetScheduleCommand : IRequest<bool>, BuildingBlocks.Authorization.Enforcement.IUnitScopedRequest
    {
        /// <summary>Where the caller may manage schedules (set by the pipeline; HR extension).</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string ScopePermission => Modules.Timesheet.Authorization.TimesheetAuthorizationCatalog.ScheduleManage;

        [System.Text.Json.Serialization.JsonIgnore]
        public BuildingBlocks.Authorization.Enforcement.UnitScope Scope { get; set; } = BuildingBlocks.Authorization.Enforcement.UnitScope.None;

        public Guid Id { get; set; }
    }
}
