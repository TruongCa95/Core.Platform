using BuildingBlocks.Authorization.Catalog;

namespace Modules.Approval.Authorization
{
    /// <summary>
    /// Permissions of the approval module: configuring approval definitions, switching a process on, acting on tasks,
    /// watching requests and managing stuck ones. Configuration is tenant-wide only; acting and watching count in the
    /// units where a role holds them. No role name decides anything: roles get these on the permission matrix screen.
    /// </summary>
    public sealed class ApprovalAuthorizationCatalog : ModuleCatalog
    {
        public const string ModuleCode = "APPROVAL";
        public const string ModuleName = "Phê duyệt";

        [Permission("Open the approval module.", IsUnitScopable = true)]
        public const string Access = ModuleCode + Separator + AccessAction;

        [Permission("View approval definitions, versions and the simulation of who would approve.")]
        public const string DefinitionView = ModuleCode + Separator + "DEFINITION_VIEW";

        [Permission("Create and edit draft approval definitions (levels, assignment, submission policy).")]
        public const string DefinitionManage = ModuleCode + Separator + "DEFINITION_MANAGE";

        [Permission("Publish or retire an approval definition version. Never changes the mode of a process.", IsHighRisk = true)]
        public const string DefinitionPublish = ModuleCode + Separator + "DEFINITION_PUBLISH";

        [Permission("Switch a process Off, Shadow or Enforce for the tenant or a unit, and set the months it applies to.", IsHighRisk = true)]
        public const string ProcessEnable = ModuleCode + Separator + "PROCESS_ENABLE";

        [Permission("See own approval tasks and approve or reject a task one is a current candidate of. Also the eligibility test of the resolver; never grants a business permission such as finalizing a month.", IsHighRisk = true, IsUnitScopable = true)]
        public const string TaskAct = ModuleCode + Separator + "TASK_ACT";

        [Permission("Watch approval requests whose every involved unit is in scope (read only).", IsUnitScopable = true)]
        public const string MonitorView = ModuleCode + Separator + "MONITOR_VIEW";

        [Permission("Assign or reassign a task, set the units of a request, retry a failed apply, reject back or cancel a request.", IsHighRisk = true)]
        public const string TaskManage = ModuleCode + Separator + "TASK_MANAGE";

        public ApprovalAuthorizationCatalog() : base(ModuleCode, ModuleName) { }
    }
}
