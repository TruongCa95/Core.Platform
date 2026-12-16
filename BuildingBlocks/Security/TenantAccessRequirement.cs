using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.Security;

/// <summary>
/// Every protected endpoint requires an authenticated caller whose token names a tenant that may use this API.
/// Part of the default, fallback and permission policies, so no endpoint can skip it.
/// </summary>
public sealed class TenantAccessRequirement : IAuthorizationRequirement
{
    public const string TenantClaim = "tenant_id";
}

/// <summary>
/// Interim tenant restriction (Phase S, until business data is tenant-isolated): only the listed tenants may use
/// the business API. Outside Development the list must not be empty (checked at startup), so this fails closed.
/// </summary>
public sealed class InterimTenantAccessOptions
{
    public const string SectionName = "Security";

    /// <summary>Tenant ids allowed on the business API. Configure as Security:InterimAllowedTenantIds.</summary>
    public string[] InterimAllowedTenantIds { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Only true in Development: an empty list then allows any tenant so local work is not blocked. Set by the
    /// host from the environment, never from configuration.
    /// </summary>
    public bool AllowAnyTenantWhenListIsEmpty { get; set; }
}

public sealed class TenantAccessHandler : AuthorizationHandler<TenantAccessRequirement>
{
    private readonly IOptions<InterimTenantAccessOptions> _options;

    public TenantAccessHandler(IOptions<InterimTenantAccessOptions> options) => _options = options;

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, TenantAccessRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return Task.CompletedTask;
        }

        var tenantId = context.User.FindFirst(TenantAccessRequirement.TenantClaim)?.Value;
        if (string.IsNullOrWhiteSpace(tenantId))
        {
            return Task.CompletedTask;
        }

        var options = _options.Value;
        var allowed = options.InterimAllowedTenantIds.Length == 0
            ? options.AllowAnyTenantWhenListIsEmpty
            : options.InterimAllowedTenantIds.Contains(tenantId, StringComparer.Ordinal);

        if (allowed)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
