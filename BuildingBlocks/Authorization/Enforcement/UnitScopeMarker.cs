using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Authorization.Enforcement;

/// <summary>
/// Remembers, for one request, that the endpoint was opened only through a role held in a unit (not tenant-wide).
/// Set by <see cref="PolicyEnforcementHandler"/>, read by <c>UnitScopeBehavior</c>.
/// </summary>
public static class UnitScopeMarker
{
    private const string Key = "authz:unit-scoped-only";

    public static void MarkUnitScopedOnly(HttpContext http, string permission) => http.Items[Key] = permission;

    /// <summary>The permission the endpoint was opened with in a unit only; null when tenant-wide (or no request).</summary>
    public static string? UnitScopedOnly(HttpContext? http) => http?.Items.TryGetValue(Key, out var value) == true ? value as string : null;
}
