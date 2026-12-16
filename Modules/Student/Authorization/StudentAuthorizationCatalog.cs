using BuildingBlocks.Authorization.Catalog;

namespace Modules.Student.Authorization;

/// <summary>Permissions of the Student module.</summary>
public sealed class StudentAuthorizationCatalog : ModuleCatalog
{
    public const string ModuleCode = "STUDENT";
    public const string ModuleName = "Students";

    [Permission("Open the Student module.")]
    public const string Access = ModuleCode + Separator + AccessAction;

    [Permission("List students.")]
    public const string View = ModuleCode + Separator + "VIEW";

    [Permission("Create a student.")]
    public const string Create = ModuleCode + Separator + "CREATE";

    [Permission("Edit a student.")]
    public const string Update = ModuleCode + Separator + "UPDATE";

    [Permission("Delete a student.")]
    public const string Delete = ModuleCode + Separator + "DELETE";

    public StudentAuthorizationCatalog() : base(ModuleCode, ModuleName) { }
}
