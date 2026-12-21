using BuildingBlocks.Models;
using BuildingBlocks.Security;

namespace Core.Platform.Middleware;

/// <summary>
/// Gives a tenant its own default catalogs (KPI criteria and scale, default tax contract type) the first time it uses
/// the API. Runs after authorization, so only a tenant that is allowed on the API, for a caller who passed the
/// permission check, ever gets rows written.
/// </summary>
public class TenantInitializationMiddleware
{
    private readonly RequestDelegate _next;

    public TenantInitializationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext)
    {
        // Only the business endpoints (the ones that check a permission) use the data the defaults belong to; the
        // caller's own profile of permissions, notifications and the like do not wait for, or depend on, the database.
        var usesBusinessData = context.GetEndpoint()?.Metadata.GetMetadata<HasPermissionAttribute>() != null;
        if (usesBusinessData && context.User.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(tenantContext.TenantId))
        {
            // Resolved here, not as a parameter: it needs the database context, which endpoints without business data never touch.
            var initializer = context.RequestServices.GetRequiredService<ITenantInitializer>();
            await initializer.EnsureAsync(tenantContext.TenantId, context.RequestAborted);
        }

        await _next(context);
    }
}
