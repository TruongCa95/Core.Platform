using System.Text.Json;
using BuildingBlocks.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Authorization.Enforcement;

/// <summary>Module access for every endpoint of a module's controllers (added by <see cref="ModuleAccessConvention"/>).</summary>
public sealed class ModuleAccessRequirement : IAuthorizationRequirement
{
    public const string PolicyPrefix = "module:";

    public ModuleAccessRequirement(string moduleCode, string accessPermission)
    {
        ModuleCode = moduleCode;
        AccessPermission = accessPermission;
    }

    public string ModuleCode { get; }
    public string AccessPermission { get; }
}

/// <summary>
/// Decides <see cref="PermissionRequirement"/> ([HasPermission]) and <see cref="ModuleAccessRequirement"/> from the
/// Auth service's versioned context. Role and permission claims in the token are never read.
/// <list type="bullet">
/// <item>Succeed only when granted. A missing context fails with a reason that becomes 503, an inactive
///   subject one that becomes 401 (<see cref="PolicyEnforcementResultHandler"/>).</item>
/// </list>
/// </summary>
public sealed class PolicyEnforcementHandler : IAuthorizationHandler
{
    public const string UnavailableReason = "authorization-unavailable";
    public const string InactiveReason = "subject-inactive";

    private readonly IRequestAuthorization _authorization;
    private readonly ILogger<PolicyEnforcementHandler> _logger;

    public PolicyEnforcementHandler(IRequestAuthorization authorization, ILogger<PolicyEnforcementHandler> logger)
    {
        _authorization = authorization;
        _logger = logger;
    }

    public async Task HandleAsync(AuthorizationHandlerContext context)
    {
        foreach (var requirement in context.PendingRequirements.ToList())
        {
            var permission = requirement switch
            {
                PermissionRequirement p => p.Permission,
                ModuleAccessRequirement m => m.AccessPermission,
                _ => null
            };
            if (permission == null) continue;

            if (context.User.Identity?.IsAuthenticated != true) continue;
            // No tenant in the token: the tenant-access requirement refuses it (403); there is no subject to ask about.
            if (string.IsNullOrWhiteSpace(context.User.FindFirst("tenant_id")?.Value))
            {
                context.Fail(new AuthorizationFailureReason(this, "no tenant"));
                continue;
            }


            // A unit-scopable permission held in at least one unit opens the endpoint; the handler then limits the
            // data to the units of that scope (IUnitScopedRequest).
            var decision = await _authorization.EvaluateInUnitAsync(permission, orgUnitId: null);
            if (decision.IsGranted)
            {
                if (decision.Reason == RequestAuthorization.GrantedInUnit && context.Resource is HttpContext http)
                    UnitScopeMarker.MarkUnitScopedOnly(http, permission);
                context.Succeed(requirement);
                continue;
            }

            _logger.LogInformation("Denied {Permission} on {Endpoint} for user {UserId} in tenant {TenantId}: {Outcome} ({Reason}), version {Version}.",
                permission, EndpointName(context), context.User.FindFirst("sub")?.Value,
                context.User.FindFirst("tenant_id")?.Value, decision.Outcome, decision.Reason, decision.Version);
            context.Fail(decision.Outcome switch
            {
                DecisionOutcome.Unavailable => new AuthorizationFailureReason(this, UnavailableReason),
                DecisionOutcome.SubjectInactive => new AuthorizationFailureReason(this, InactiveReason),
                _ => new AuthorizationFailureReason(this, $"{permission}: {decision.Reason}")
            });
        }
    }

    private static string? EndpointName(AuthorizationHandlerContext context) =>
        (context.Resource as HttpContext)?.GetEndpoint()?.DisplayName;
}

/// <summary>
/// Maps enforced denials to the right status: no context → 503, inactive user or tenant → 401, otherwise 403.
/// The body never says which permission was missing.
/// </summary>
public sealed class PolicyEnforcementResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden && authorizeResult.AuthorizationFailure is { } failure)
        {
            var reasons = failure.FailureReasons.Select(r => r.Message).ToList();
            if (reasons.Contains(PolicyEnforcementHandler.UnavailableReason))
            {
                await WriteAsync(context, StatusCodes.Status503ServiceUnavailable, "Authorization is temporarily unavailable. Please retry.");
                return;
            }
            if (reasons.Contains(PolicyEnforcementHandler.InactiveReason))
            {
                await WriteAsync(context, StatusCodes.Status401Unauthorized, "Unauthorized access.");
                return;
            }
        }
        await _default.HandleAsync(next, context, policy, authorizeResult);
    }

    private static Task WriteAsync(HttpContext context, int status, string message)
    {
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";
        if (status == StatusCodes.Status503ServiceUnavailable) context.Response.Headers.RetryAfter = "5";
        return context.Response.WriteAsync(JsonSerializer.Serialize(new { error = message, statusCode = status, correlationId = context.TraceIdentifier }));
    }
}
