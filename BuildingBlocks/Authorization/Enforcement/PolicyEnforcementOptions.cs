namespace BuildingBlocks.Authorization.Enforcement;

/// <summary>
/// Configuration section "Authorization". Permissions are always enforced from the Auth service's versioned context
/// (the permission matrix): no context means 503, an inactive user or tenant 401, a missing permission 403.
/// </summary>
public sealed class PolicyEnforcementOptions
{
    public const string SectionName = "Authorization";

    /// <summary>
    /// V (D7): a request is authorized only against a tenant policy version the Auth service confirmed less than this
    /// many seconds ago. High-risk operations always confirm it again (V = 0).
    /// </summary>
    public int VersionCheckSeconds { get; set; } = 5;

    /// <summary>Longest time a cached context is kept even when its version still matches (memory bound only).</summary>
    public int ContextMaxAgeSeconds { get; set; } = 300;

    public int MaxCachedContexts { get; set; } = 10_000;

    public int MaxCachedTenants { get; set; } = 1_000;

    /// <summary>Base address of the Auth service. Defaults to JwtSettings:Authority.</summary>
    public string? ServiceBaseUrl { get; set; }

    /// <summary>This API's service client (POST /oauth2/token). The secret comes from user-secrets or the environment, never a file.</summary>
    public string? ClientId { get; set; }

    public string? ClientSecret { get; set; }

    public TimeSpan VersionCheckInterval => TimeSpan.FromSeconds(VersionCheckSeconds);

    public TimeSpan ContextMaxAge => TimeSpan.FromSeconds(ContextMaxAgeSeconds);

    /// <summary>Every configuration error, so startup can refuse a configuration that would not fail closed.</summary>
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (VersionCheckSeconds is < 0 or > 60) errors.Add("Authorization:VersionCheckSeconds must be between 0 and 60.");
        if (ContextMaxAgeSeconds is < 1 or > 3600) errors.Add("Authorization:ContextMaxAgeSeconds must be between 1 and 3600.");
        if (MaxCachedContexts < 1 || MaxCachedTenants < 1) errors.Add("Authorization cache sizes must be positive.");
        if (string.IsNullOrWhiteSpace(ClientId) || string.IsNullOrWhiteSpace(ClientSecret))
            errors.Add("Authorization:ClientId and Authorization:ClientSecret are required to enforce permissions " +
                       "(register the service client in the Auth service; give the secret through user-secrets or the environment).");
        if (string.IsNullOrWhiteSpace(ServiceBaseUrl) || !Uri.TryCreate(ServiceBaseUrl, UriKind.Absolute, out _))
            errors.Add("Authorization:ServiceBaseUrl (or JwtSettings:Authority) must be an absolute URL.");
        return errors;
    }
}
