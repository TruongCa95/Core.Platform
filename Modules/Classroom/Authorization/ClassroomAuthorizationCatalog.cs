using BuildingBlocks.Authorization.Catalog;

namespace Modules.Classroom.Authorization;

/// <summary>Permissions of the Classroom module.</summary>
public sealed class ClassroomAuthorizationCatalog : ModuleCatalog
{
    public const string ModuleCode = "CLASSROOM";
    public const string ModuleName = "Classrooms";

    [Permission("Open the Classroom module.", IsUnitScopable = true)]
    public const string Access = ModuleCode + Separator + AccessAction;

    [Permission("List classrooms and view one classroom.", IsUnitScopable = true)]
    public const string View = ModuleCode + Separator + "VIEW";

    [Permission("Create a classroom.", IsUnitScopable = true)]
    public const string Create = ModuleCode + Separator + "CREATE";

    [Permission("Edit a classroom.", IsUnitScopable = true)]
    public const string Update = ModuleCode + Separator + "UPDATE";

    [Permission("Delete a classroom.", IsUnitScopable = true)]
    public const string Delete = ModuleCode + Separator + "DELETE";

    public ClassroomAuthorizationCatalog() : base(ModuleCode, ModuleName) { }
}
