using BuildingBlocks.Authorization.Catalog;

namespace Modules.Organization.Authorization
{
    /// <summary>
    /// Permissions of the Organization module (HR extension, Phase 1): employees, job positions and their dated
    /// assignments to units. Editing a person's record is tenant-wide only (the record is shared by every unit they
    /// work in); a unit manager may view and assign people in their own units.
    /// </summary>
    public sealed class OrganizationAuthorizationCatalog : ModuleCatalog
    {
        public const string ModuleCode = "ORGANIZATION";
        public const string ModuleName = "Nhân sự";

        [Permission("Open the Organization (HR) module.", IsUnitScopable = true)]
        public const string Access = ModuleCode + Separator + AccessAction;

        [Permission("List employees and view one employee with their assignments (in a center: those assigned there).", IsUnitScopable = true)]
        public const string EmployeeView = ModuleCode + Separator + "EMPLOYEE_VIEW";

        [Permission("Create and edit employee records, link a login, import the existing teachers.")]
        public const string EmployeeManage = ModuleCode + Separator + "EMPLOYEE_MANAGE";

        [Permission("Assign an employee to a position at a center, change or end the assignment.", IsUnitScopable = true)]
        public const string AssignmentManage = ModuleCode + Separator + "ASSIGNMENT_MANAGE";

        [Permission("Create and edit the tenant's job positions.")]
        public const string PositionManage = ModuleCode + Separator + "POSITION_MANAGE";

        [Permission("List the teachers who can be scheduled or given a class (names only).", IsUnitScopable = true)]
        public const string TeacherView = ModuleCode + Separator + "TEACHER_VIEW";

        public OrganizationAuthorizationCatalog() : base(ModuleCode, ModuleName) { }
    }
}
