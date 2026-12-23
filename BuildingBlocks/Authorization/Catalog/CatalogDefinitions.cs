using System.Reflection;

namespace BuildingBlocks.Authorization.Catalog;

// The authorization catalog is defined in code, one ModuleCatalog per module (Modules/<X>/Authorization). The Auth
// service's catalog is synced from it, and an administrator can only grant what this code implements. Every decision
// comes from the permission matrix (the Auth service's versioned context); no role name decides anything.
//
// Naming (D22): dotted UPPER case. <MODULE>.ACCESS opens a module; <MODULE>.<ACTION> is one operation.
// An endpoint names its permission with [HasPermission(...)]; the startup convention checks every endpoint.

/// <summary>The building blocks of every permission code.</summary>
public static class CatalogCode
{
    /// <summary>Separates the segments of a code: MODULE.ACTION.</summary>
    public const string Separator = ".";

    /// <summary>The action name of a module's access permission (MODULE.ACCESS).</summary>
    public const string AccessAction = "ACCESS";
}

/// <summary>A module's HTTP surface. Access to it needs <see cref="AccessPermission"/> AND the action permission.</summary>
public sealed record ModuleDefinition(string Code, string Name)
{
    public string AccessPermission => Code + CatalogCode.Separator + CatalogCode.AccessAction;
}

public enum PermissionKind
{
    /// <summary>Opens the module. Implies no action.</summary>
    Access,
    /// <summary>One operation. Does not imply module access.</summary>
    Action
}

public enum PermissionScope
{
    /// <summary>Granted inside a tenant, by a tenant administrator (subject to the "grant only what you hold" rule).</summary>
    Tenant,
    /// <summary>Exists only in the platform tenant.</summary>
    Platform
}

/// <param name="IsHighRisk">
/// A high-risk operation (D8): checked against a freshly confirmed policy version before it starts and again inside
/// the database transaction just before commit; the write is rolled back if the permission was revoked meanwhile.
/// </param>
/// <param name="IsUnitScopable">
/// The code also counts when a role is held in one unit (HR extension, Phase 1): the holder may then act only on the
/// data of that unit. Without it, only a tenant-wide assignment grants the code.
/// </param>
public sealed record PermissionDefinition(
    string Code,
    string ModuleCode,
    PermissionKind Kind,
    string Description,
    PermissionScope Scope = PermissionScope.Tenant,
    bool IsDelegable = true,
    bool IsHighRisk = false,
    bool IsUnitScopable = false);

/// <summary>Marks a permission code constant of a <see cref="ModuleCatalog"/> and describes it.</summary>
[AttributeUsage(AttributeTargets.Field)]
public sealed class PermissionAttribute : Attribute
{
    public PermissionAttribute(string description) => Description = description;

    public string Description { get; }

    /// <summary>See <see cref="PermissionDefinition.IsHighRisk"/>.</summary>
    public bool IsHighRisk { get; set; }

    /// <summary>See <see cref="PermissionDefinition.IsUnitScopable"/>.</summary>
    public bool IsUnitScopable { get; set; }
}

/// <summary>What the rest of the application needs from a module's catalog.</summary>
public interface IAuthorizationCatalogContributor
{
    ModuleDefinition Module { get; }
    IReadOnlyList<PermissionDefinition> Permissions { get; }
}

/// <summary>
/// A module's catalog: its code and name, and one <c>[Permission("...")] public const string X = ...;</c> per
/// permission, so the constant used in [HasPermission(...)] and the catalog entry are the same declaration. The code
/// equal to the module's access permission (MODULE.ACCESS) is the access permission; every other code is an action.
/// </summary>
public abstract class ModuleCatalog : IAuthorizationCatalogContributor
{
    protected ModuleCatalog(string moduleCode, string moduleName)
    {
        Module = new ModuleDefinition(moduleCode, moduleName);
        Permissions = GetType()
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (Code: (string)field.GetRawConstantValue()!, Attribute: field.GetCustomAttribute<PermissionAttribute>()))
            .Where(entry => entry.Attribute != null)
            .Select(entry => new PermissionDefinition(
                entry.Code,
                moduleCode,
                entry.Code == Module.AccessPermission ? PermissionKind.Access : PermissionKind.Action,
                entry.Attribute!.Description,
                IsHighRisk: entry.Attribute.IsHighRisk,
                IsUnitScopable: entry.Attribute.IsUnitScopable))
            .ToList();
    }

    public ModuleDefinition Module { get; }

    public IReadOnlyList<PermissionDefinition> Permissions { get; }

    // For the permission constants of derived catalogs: MODULE + Separator + ACTION.
    protected const string Separator = CatalogCode.Separator;
    protected const string AccessAction = CatalogCode.AccessAction;
}
