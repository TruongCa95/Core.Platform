using BuildingBlocks.Authorization.Catalog;

namespace Modules.Audit.Authorization
{
    /// <summary>
    /// Permissions of the audit module: reading the trail of changes every module records. A line belongs to the unit
    /// the change was made in, so a role held in one unit reads only the lines of that unit.
    /// </summary>
    public sealed class AuditAuthorizationCatalog : ModuleCatalog
    {
        public const string ModuleCode = "AUDIT";
        public const string ModuleName = "Nhật ký thay đổi";

        [Permission("Open the audit module.", IsUnitScopable = true)]
        public const string Access = ModuleCode + Separator + AccessAction;

        [Permission("Read the change log of the units in scope. A line of no unit is only for a tenant-wide holder.", IsUnitScopable = true)]
        public const string View = ModuleCode + Separator + "VIEW";

        public AuditAuthorizationCatalog() : base(ModuleCode, ModuleName) { }
    }
}
