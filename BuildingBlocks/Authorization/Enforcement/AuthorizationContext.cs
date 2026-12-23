namespace BuildingBlocks.Authorization.Enforcement;

/// <summary>
/// A user's effective grants in one tenant, as the Auth service computed them from a single consistent read
/// together with the tenant's policy <see cref="Version"/>. Holds codes only, never personal data.
/// </summary>
/// <param name="Permissions">Held tenant-wide.</param>
/// <param name="UnitPermissions">
/// Unit id → codes held only in that unit (HR extension, Phase 1): roles assigned in one unit, unit-scopable
/// codes only, never repeating a tenant-wide code. Empty when no role is held in a unit.
/// </param>
public sealed record AuthorizationContextSnapshot(
    string TenantId,
    Guid UserId,
    long Version,
    bool UserActive,
    bool TenantActive,
    IReadOnlySet<string> Permissions,
    IReadOnlyList<string> Roles,
    IReadOnlyDictionary<Guid, IReadOnlySet<string>>? UnitPermissions = null)
{
    public static readonly IReadOnlyDictionary<Guid, IReadOnlySet<string>> NoUnits = new Dictionary<Guid, IReadOnlySet<string>>();

    public bool IsActive => UserActive && TenantActive;

    public IReadOnlyDictionary<Guid, IReadOnlySet<string>> Units => UnitPermissions ?? NoUnits;

    /// <summary>Held tenant-wide.</summary>
    public bool Has(string permission) => IsActive && Permissions.Contains(permission);

    /// <summary>Held tenant-wide or in <paramref name="orgUnitId"/>.</summary>
    public bool HasIn(string permission, Guid orgUnitId) =>
        Has(permission) || (IsActive && Units.TryGetValue(orgUnitId, out var codes) && codes.Contains(permission));
}

/// <summary>
/// Where the caller may use a permission (HR extension, Phase 1): everywhere in the tenant, in some units only, or
/// nowhere. A query keeps the rows of <see cref="Units"/> unless <see cref="IsAll"/>; a write checks the row's unit.
/// </summary>
public sealed record UnitScope(bool IsAll, IReadOnlySet<Guid> Units)
{
    public static readonly UnitScope All = new(true, new HashSet<Guid>());
    public static readonly UnitScope None = new(false, new HashSet<Guid>());

    public static UnitScope Of(IEnumerable<Guid> centers)
    {
        var set = centers.ToHashSet();
        return set.Count == 0 ? None : new UnitScope(false, set);
    }

    public bool IsNone => !IsAll && Units.Count == 0;

    /// <summary>Whether a row of <paramref name="orgUnitId"/> is in scope. A row without a unit only for <see cref="All"/>.</summary>
    public bool Includes(Guid? orgUnitId) => IsAll || (orgUnitId.HasValue && Units.Contains(orgUnitId.Value));

    /// <summary>
    /// The scope narrowed by a filter the client sent (it can only narrow, never widen). Null keeps the scope.
    /// </summary>
    public UnitScope Intersect(UnitScope other) =>
        IsAll ? other : other.IsAll ? this : Of(Units.Where(other.Units.Contains));

    public UnitScope Narrow(Guid? orgUnitId) =>
        orgUnitId == null ? this : Includes(orgUnitId) ? new UnitScope(false, new HashSet<Guid> { orgUnitId.Value }) : None;
}

/// <summary>The Auth service could not confirm the tenant's policy version or deliver a context: deny (503).</summary>
public sealed class AuthorizationUnavailableException : Exception
{
    public AuthorizationUnavailableException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>The Auth service refused the caller's token as a subject (inactive, revoked key, wrong shape): deny (401).</summary>
public sealed class SubjectRejectedException : Exception
{
    public SubjectRejectedException(string message) : base(message) { }
}

public enum DecisionOutcome
{
    Granted,
    /// <summary>The context is current and does not hold the permission (403).</summary>
    Denied,
    /// <summary>No current context: the Auth service is unreachable or answered unexpectedly (503).</summary>
    Unavailable,
    /// <summary>The user or tenant is no longer active, or the token is not a usable subject (401).</summary>
    SubjectInactive
}

/// <param name="Version">The tenant policy version the decision was made under, when there was a context.</param>
public sealed record AuthorizationDecision(DecisionOutcome Outcome, string Permission, long? Version, string Reason)
{
    public bool IsGranted => Outcome == DecisionOutcome.Granted;
}
