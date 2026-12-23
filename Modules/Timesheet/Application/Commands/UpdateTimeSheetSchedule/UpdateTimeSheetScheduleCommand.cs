using MediatR;

namespace Modules.Timesheet.Application.Commands.UpdateTimeSheetSchedule
{
    public class UpdateTimeSheetScheduleCommand : IRequest<bool>, BuildingBlocks.Identity.IReferencesUsers, BuildingBlocks.Authorization.Enforcement.IUnitScopedRequest
    {
        /// <summary>Where the caller may manage schedules (set by the pipeline; HR extension).</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string ScopePermission => Modules.Timesheet.Authorization.TimesheetAuthorizationCatalog.ScheduleManage;

        [System.Text.Json.Serialization.JsonIgnore]
        public BuildingBlocks.Authorization.Enforcement.UnitScope Scope { get; set; } = BuildingBlocks.Authorization.Enforcement.UnitScope.None;

        public Guid Id { get; set; }
        public Guid ClassroomId { get; set; }
        public Guid TeacherId { get; set; }
        public DateTime ScheduledDate { get; set; }
        public string StartTime { get; set; } = "18:00";
        public string EndTime { get; set; } = "19:30";
        public string? RoomName { get; set; }
        public string? Note { get; set; }

        public IEnumerable<Guid?> ReferencedUserIds() => new Guid?[] { TeacherId };
    }
}
