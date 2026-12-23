using MediatR;

namespace Modules.Timesheet.Application.Commands.CloneWeekTimeSheetSchedule
{
    public class CloneWeekTimeSheetScheduleCommand : IRequest<CloneWeekTimeSheetScheduleResult>, BuildingBlocks.Authorization.Enforcement.IUnitScopedRequest
    {
        /// <summary>Where the caller may manage schedules (set by the pipeline; HR extension).</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string ScopePermission => Modules.Timesheet.Authorization.TimesheetAuthorizationCatalog.ScheduleManage;

        [System.Text.Json.Serialization.JsonIgnore]
        public BuildingBlocks.Authorization.Enforcement.UnitScope Scope { get; set; } = BuildingBlocks.Authorization.Enforcement.UnitScope.None;

        /// <summary>
        /// Any date within the source week (Monday - Sunday).
        /// </summary>
        public DateTime SourceWeekDate { get; set; }

        /// <summary>
        /// Any date within the target week (Monday - Sunday).
        /// </summary>
        public DateTime TargetWeekDate { get; set; }

        /// <summary>
        /// Optional filter: clone schedules for a specific classroom only.
        /// </summary>
        public Guid? ClassroomId { get; set; }

        /// <summary>
        /// Optional filter: clone schedules for a specific teacher only.
        /// </summary>
        public Guid? TeacherId { get; set; }

        /// <summary>
        /// Optional filter: only clone specific days of week (e.g., Monday, Wednesday, Friday).
        /// When null or empty, all days in the source week are cloned.
        /// </summary>
        public List<DayOfWeek>? DaysOfWeek { get; set; }

        /// <summary>
        /// Skip creating a schedule if an active one already exists for the same classroom, date, start time, and end time.
        /// </summary>
        public bool SkipDuplicates { get; set; } = true;
    }
}
