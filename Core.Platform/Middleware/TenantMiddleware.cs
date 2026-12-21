using BuildingBlocks.Models;

namespace Core.Platform.Middleware;

/// <summary>
/// Puts the signed-in user's tenant (the token's tenant_id) where the data layer reads it, so every query and save is
/// limited to that tenant. Runs right after authentication.
/// </summary>
public class TenantMiddleware
{
    private readonly RequestDelegate _next;

    public TenantMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var tenantClaim = context.User.FindFirst("tenant_id");
            if (tenantClaim != null && !string.IsNullOrWhiteSpace(tenantClaim.Value))
            {
                tenantContext.TenantId = tenantClaim.Value;
            }
        }

        await _next(context);
    }
}
