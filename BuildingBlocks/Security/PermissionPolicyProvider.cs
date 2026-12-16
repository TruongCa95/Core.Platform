using BuildingBlocks.Authorization.Catalog;
using BuildingBlocks.Authorization.Enforcement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.Security;

/// <summary>
/// Policies for [HasPermission("CODE")] and for module access ("module:CODE"). Each carries the same baseline as the
/// default policy (an authenticated caller of an allowed tenant), because an endpoint's policies replace the default.
/// A name the catalog does not define never succeeds.
/// </summary>
public class PermissionPolicyProvider : DefaultAuthorizationPolicyProvider
{
    /// <summary>The JwtBearer scheme name (JwtBearerDefaults.AuthenticationScheme), as the default policy uses.</summary>
    public const string BearerScheme = "Bearer";

    private readonly AuthorizationCatalog _catalog;

    public PermissionPolicyProvider(IOptions<AuthorizationOptions> options, AuthorizationCatalog catalog) : base(options)
    {
        _catalog = catalog;
    }

    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        var policy = await base.GetPolicyAsync(policyName);
        if (policy != null)
        {
            return policy;
        }

        var builder = new AuthorizationPolicyBuilder(BearerScheme)
            .RequireAuthenticatedUser()
            .AddRequirements(new TenantAccessRequirement());

        if (policyName.StartsWith(ModuleAccessRequirement.PolicyPrefix, StringComparison.Ordinal))
        {
            var module = _catalog.FindModule(policyName[ModuleAccessRequirement.PolicyPrefix.Length..]);
            return module == null
                ? builder.AddRequirements(new AssertionRequirement(_ => false)).Build()
                : builder.AddRequirements(new ModuleAccessRequirement(module.Code, module.AccessPermission)).Build();
        }

        return _catalog.FindPermission(policyName) == null
            ? builder.AddRequirements(new AssertionRequirement(_ => false)).Build()
            : builder.AddRequirements(new PermissionRequirement(policyName)).Build();
    }
}
