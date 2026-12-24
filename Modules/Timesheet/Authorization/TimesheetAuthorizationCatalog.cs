using BuildingBlocks.Authorization.Catalog;

namespace Modules.Timesheet.Authorization;

/// <summary>Permissions of the Timesheet module: timesheets, teaching schedules and month closing.</summary>
public sealed class TimesheetAuthorizationCatalog : ModuleCatalog
{
    public const string ModuleCode = "TIMESHEET";
    public const string ModuleName = "Timesheets";

    [Permission("Open the Timesheet module.", IsUnitScopable = true)]
    public const string Access = ModuleCode + Separator + AccessAction;

    [Permission("List timesheets.", IsUnitScopable = true)]
    public const string View = ModuleCode + Separator + "VIEW";

    [Permission("View every teacher's timesheets and year report; without it only one's own.", IsUnitScopable = true)]
    public const string ViewAll = ModuleCode + Separator + "VIEW_ALL";

    [Permission("Record a timesheet.", IsUnitScopable = true)]
    public const string Create = ModuleCode + Separator + "CREATE";

    [Permission("Edit a timesheet.", IsUnitScopable = true)]
    public const string Update = ModuleCode + Separator + "UPDATE";

    [Permission("Delete a timesheet.", IsUnitScopable = true)]
    public const string Delete = ModuleCode + Separator + "DELETE";

    [Permission("View teaching schedules.", IsUnitScopable = true)]
    public const string ScheduleView = ModuleCode + Separator + "SCHEDULE_VIEW";

    [Permission("Create, clone, edit and delete teaching schedules.", IsUnitScopable = true)]
    public const string ScheduleManage = ModuleCode + Separator + "SCHEDULE_MANAGE";

    [Permission("View a month's lock status and one's own submission state.")]
    public const string ClosingView = ModuleCode + Separator + "CLOSING_VIEW";

    [Permission("View every teacher's submission state for a month.")]
    public const string SubmissionView = ModuleCode + Separator + "SUBMISSION_VIEW";

    [Permission("Lock or unlock a month for editing.", IsHighRisk = true)]
    public const string PeriodLock = ModuleCode + Separator + "PERIOD_LOCK";

    [Permission("Submit one's own month for review.")]
    public const string Submit = ModuleCode + Separator + "SUBMIT";

    [Permission("Submit a teacher's month on their behalf, when the published approval flow allows it.", IsUnitScopable = true)]
    public const string SubmitOnBehalf = ModuleCode + Separator + "SUBMIT_ON_BEHALF";

    [Permission("Finalize a teacher's month.", IsHighRisk = true)]
    public const string Finalize = ModuleCode + Separator + "FINALIZE";

    [Permission("Reopen a teacher's finalized month.", IsHighRisk = true)]
    public const string Reopen = ModuleCode + Separator + "REOPEN";

    [Permission("Edit timesheets of a locked or submitted month.", IsUnitScopable = true)]
    public const string LockedEdit = ModuleCode + Separator + "LOCKED_EDIT";

    public TimesheetAuthorizationCatalog() : base(ModuleCode, ModuleName) { }
}
