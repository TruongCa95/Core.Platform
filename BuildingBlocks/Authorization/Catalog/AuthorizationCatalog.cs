using System.Reflection;
using System.Text.RegularExpressions;

namespace BuildingBlocks.Authorization.Catalog;

/// <summary>
/// The combined catalog of every module. <see cref="Validate"/> lists every rule violation; a catalog with
/// violations stops the application at startup (and fails the architecture tests).
/// </summary>
public sealed class AuthorizationCatalog
{
    private static readonly Regex ModuleCodePattern = new("^[A-Z][A-Z0-9_]*$", RegexOptions.CultureInvariant);
    private static readonly Regex PermissionCodePattern = new("^[A-Z][A-Z0-9_]*\\.[A-Z][A-Z0-9_]*$", RegexOptions.CultureInvariant);

    private readonly Dictionary<string, PermissionDefinition> _permissions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ModuleDefinition> _modules = new(StringComparer.Ordinal);

    public AuthorizationCatalog(IEnumerable<IAuthorizationCatalogContributor> contributors)
    {
        Contributors = contributors.OrderBy(c => c.Module.Code, StringComparer.Ordinal).ToList();
        // First definition wins; duplicates are reported by Validate().
        foreach (var permission in Permissions) _permissions.TryAdd(permission.Code, permission);
        foreach (var module in Modules) _modules.TryAdd(module.Code, module);
    }

    public IReadOnlyList<IAuthorizationCatalogContributor> Contributors { get; }

    public IEnumerable<ModuleDefinition> Modules => Contributors.Select(c => c.Module);

    public IEnumerable<PermissionDefinition> Permissions => Contributors.SelectMany(c => c.Permissions);

    /// <summary>The definition of a permission code, or null when the running application does not implement it.</summary>
    public PermissionDefinition? FindPermission(string code) =>
        _permissions.TryGetValue(code, out var permission) ? permission : null;

    public ModuleDefinition? FindModule(string code) => _modules.TryGetValue(code, out var module) ? module : null;

    /// <summary>The catalog of the assembly that hosts a module's controllers, if any.</summary>
    public IAuthorizationCatalogContributor? ContributorFor(Assembly assembly) =>
        Contributors.FirstOrDefault(c => c.GetType().Assembly == assembly);

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        var codes = new HashSet<string>(StringComparer.Ordinal);

        foreach (var group in Modules.GroupBy(m => m.Code).Where(g => g.Count() > 1))
            errors.Add($"Module {group.Key} is defined more than once.");

        foreach (var contributor in Contributors)
        {
            var module = contributor.Module;
            if (!ModuleCodePattern.IsMatch(module.Code)) errors.Add($"Module code {module.Code} is not UPPER_SNAKE.");

            var access = contributor.Permissions.Where(p => p.Kind == PermissionKind.Access).ToList();
            if (access.Count != 1 || access[0].Code != module.AccessPermission)
                errors.Add($"Module {module.Code} must define exactly one access permission, {module.AccessPermission}.");

            foreach (var permission in contributor.Permissions)
            {
                if (!codes.Add(permission.Code)) errors.Add($"Permission {permission.Code} is defined more than once.");
                if (!PermissionCodePattern.IsMatch(permission.Code)) errors.Add($"Permission {permission.Code} is not <MODULE>.<ACTION>.");
                if (permission.ModuleCode != module.Code || !permission.Code.StartsWith(module.Code + CatalogCode.Separator, StringComparison.Ordinal))
                    errors.Add($"Permission {permission.Code} must belong to module {module.Code}.");
                if (string.IsNullOrWhiteSpace(permission.Description)) errors.Add($"Permission {permission.Code} has no description.");
                if (permission.IsHighRisk && permission.Kind != PermissionKind.Action)
                    errors.Add($"Permission {permission.Code}: only an action can be high-risk.");
            }
        }

        return errors;
    }
}
