namespace BuildingBlocks.Authorization.Enforcement;

/// <summary>
/// A user's effective grants in one tenant, as the Auth service computed them from a single consistent read
/// together with the tenant's policy <see cref="Version"/>. Holds codes only, never personal data.
/// </summary>
public sealed record AuthorizationContextSnapshot(
    string TenantId,
    Guid UserId,
    long Version,
    bool UserActive,
    bool TenantActive,
    IReadOnlySet<string> Permissions,
    IReadOnlyList<string> Roles)
{
    public bool IsActive => UserActive && TenantActive;

    public bool Has(string permission) => IsActive && Permissions.Contains(permission);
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
