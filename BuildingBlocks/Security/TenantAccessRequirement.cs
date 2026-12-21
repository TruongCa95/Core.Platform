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
/// Interim tenant restriction (Phase S, until business data is tenant-isolated in Phase 4): only the listed tenants
/// may use the business API. The list must not be empty in any environment (checked at startup), so this fails closed.
/// </summary>
public sealed class InterimTenantAccessOptions
{
    public const string SectionName = "Security";

    /// <summary>Tenant ids allowed on the business API. Configure as Security:InterimAllowedTenantIds.</summary>
    public string[] InterimAllowedTenantIds { get; set; } = Array.Empty<string>();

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

        // An empty list allows nobody (the host refuses to start with one anyway).
        if (_options.Value.InterimAllowedTenantIds.Contains(tenantId, StringComparer.Ordinal))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
