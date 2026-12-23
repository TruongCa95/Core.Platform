using BuildingBlocks.Authorization.Catalog;

namespace Modules.WorkSchedule.Authorization
{
    /// <summary>
    /// Permissions of the work schedule module (HR extension, Phase 2): shifts, weekly rules and exceptions of the
    /// staff, the overlap warnings, and the audit trail. A schedule belongs to the unit the work is done in, so a
    /// role held in one unit reaches only the sessions at that unit. Not about teaching schedules (TIMESHEET.SCHEDULE_*).
    /// </summary>
    public sealed class WorkScheduleAuthorizationCatalog : ModuleCatalog
    {
        public const string ModuleCode = "WORK_SCHEDULE";
        public const string ModuleName = "Lịch làm việc";

        [Permission("Open the work schedule module.", IsUnitScopable = true)]
        public const string Access = ModuleCode + Separator + AccessAction;

        [Permission("List the shifts (named working hours).", IsUnitScopable = true)]
        public const string ShiftView = ModuleCode + Separator + "SHIFT_VIEW";

        [Permission("Create, edit and switch off shifts. A shift of no unit (usable everywhere) needs the permission tenant-wide.", IsUnitScopable = true)]
        public const string ShiftManage = ModuleCode + Separator + "SHIFT_MANAGE";

        [Permission("See the work schedule, rules and change log of everyone working in the unit.", IsUnitScopable = true)]
        public const string ScheduleView = ModuleCode + Separator + "SCHEDULE_VIEW";

        [Permission("Create and end weekly rules, add one-off shifts, cancel, change hours or replace the person of a session.", IsUnitScopable = true)]
        public const string ScheduleManage = ModuleCode + Separator + "SCHEDULE_MANAGE";

        [Permission("Change sessions whose day has already passed (a reason is required).", IsUnitScopable = true)]
        public const string EditPast = ModuleCode + Separator + "EDIT_PAST";

        [Permission("See one's own work schedule (the employee record linked to the login).")]
        public const string MyView = ModuleCode + Separator + "MY_VIEW";

        [Permission("List work sessions that overlap teaching sessions and mark them as seen.", IsUnitScopable = true)]
        public const string ConflictReview = ModuleCode + Separator + "CONFLICT_REVIEW";

        public WorkScheduleAuthorizationCatalog() : base(ModuleCode, ModuleName) { }
    }
}
