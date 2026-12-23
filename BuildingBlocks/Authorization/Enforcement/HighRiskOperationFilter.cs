using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Authorization.Enforcement;

/// <summary>Creates <see cref="HighRiskOperationFilter"/> per request with its permission (added by the convention).</summary>
public sealed class HighRiskOperationFilterFactory : IFilterFactory
{
    public HighRiskOperationFilterFactory(string permission) => Permission = permission;

    public string Permission { get; }

    public bool IsReusable => false;

    public IFilterMetadata CreateInstance(IServiceProvider serviceProvider) => new HighRiskOperationFilter(
        Permission,
        serviceProvider.GetRequiredService<IRequestAuthorization>(),
        serviceProvider.GetRequiredService<HighRiskCommitCheck>());
}

/// <summary>
/// High-risk operations (D8, §4.4):
/// <list type="number">
/// <item>Before the action: the tenant's version is confirmed with the Auth service now (V = 0) and the permission evaluated.</item>
/// <item>The permission is registered with <see cref="HighRiskCommitCheck"/>, which the unit of work runs right before it
///   saves: confirmed and evaluated again. If now denied (or unavailable) nothing is saved and the response becomes
///   403 (or 503/401).</item>
/// </list>
/// Every change of a request is saved by the unit of work in one SaveChanges (one database transaction), so a refusal
/// at that point leaves nothing of the operation behind. A revocation committed after the second check affects only
/// later requests; the remaining window is the time between that check and the save.
/// </summary>
public sealed class HighRiskOperationFilter : IAsyncActionFilter
{
    private readonly string _permission;
    private readonly IRequestAuthorization _authorization;
    private readonly HighRiskCommitCheck _commitCheck;

    public HighRiskOperationFilter(string permission, IRequestAuthorization authorization, HighRiskCommitCheck commitCheck)
    {
        _permission = permission;
        _authorization = authorization;
        _commitCheck = commitCheck;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var first = await _authorization.EvaluateInUnitAsync(_permission, orgUnitId: null, confirmVersionNow: true,
            context.HttpContext.RequestAborted);
        if (!first.IsGranted)
        {
            context.Result = Refusal(first, context.HttpContext);
            return;
        }

        _commitCheck.Require(_permission);
        await next();
    }

    private static IActionResult Refusal(AuthorizationDecision decision, HttpContext http)
    {
        var (status, message) = decision.Outcome switch
        {
            DecisionOutcome.Unavailable => (StatusCodes.Status503ServiceUnavailable, "Authorization is temporarily unavailable. Please retry."),
            DecisionOutcome.SubjectInactive => (StatusCodes.Status401Unauthorized, "Unauthorized access."),
            _ => (StatusCodes.Status403Forbidden, "You are not allowed to perform this operation.")
        };
        if (status == StatusCodes.Status503ServiceUnavailable) http.Response.Headers.RetryAfter = "5";
        return new ContentResult
        {
            StatusCode = status,
            ContentType = "application/json",
            Content = JsonSerializer.Serialize(new { error = message, statusCode = status, correlationId = http.TraceIdentifier })
        };
    }
}
