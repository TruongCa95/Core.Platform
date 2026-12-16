using BuildingBlocks.Authorization.Catalog;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.Authorization.Enforcement;

/// <summary>Evaluates permissions for the current request against the Auth service's versioned context.</summary>
public interface IRequestAuthorization
{
    /// <summary>
    /// The decision for one permission. An action needs its module's access permission AND itself; nothing is
    /// inferred. A code the running application does not implement is denied. With <paramref name="confirmVersionNow"/>
    /// the tenant's version is confirmed with the Auth service for this call (V = 0).
    /// </summary>
    Task<AuthorizationDecision> EvaluateAsync(string permission, bool confirmVersionNow = false, CancellationToken cancellationToken = default);

    /// <summary>The current context itself (for /api/authorization/me). Throws like the provider.</summary>
    Task<AuthorizationContextSnapshot> GetContextAsync(CancellationToken cancellationToken = default);
}

/// <summary>Scoped: one context per request unless a fresh version is demanded.</summary>
public sealed class RequestAuthorization : IRequestAuthorization
{
    private readonly IHttpContextAccessor _http;
    private readonly AuthorizationContextProvider _provider;
    private readonly AuthorizationCatalog _catalog;
    private readonly IOptionsMonitor<PolicyEnforcementOptions> _options;
    private Task<AuthorizationContextSnapshot>? _context;

    public RequestAuthorization(
        IHttpContextAccessor http,
        AuthorizationContextProvider provider,
        AuthorizationCatalog catalog,
        IOptionsMonitor<PolicyEnforcementOptions> options)
    {
        _http = http;
        _provider = provider;
        _catalog = catalog;
        _options = options;
    }

    public Task<AuthorizationContextSnapshot> GetContextAsync(CancellationToken cancellationToken = default) =>
        _context ??= LoadAsync(_options.CurrentValue.VersionCheckInterval, cancellationToken);

    public async Task<AuthorizationDecision> EvaluateAsync(string permission, bool confirmVersionNow = false, CancellationToken cancellationToken = default)
    {
        var definition = _catalog.FindPermission(permission);
        var module = definition == null ? null : _catalog.FindModule(definition.ModuleCode);
        if (definition == null || module == null)
            return new AuthorizationDecision(DecisionOutcome.Denied, permission, null, "unknown permission");

        AuthorizationContextSnapshot context;
        try
        {
            context = confirmVersionNow
                ? await LoadAsync(TimeSpan.Zero, cancellationToken)
                : await GetContextAsync(cancellationToken);
        }
        catch (AuthorizationUnavailableException)
        {
            return new AuthorizationDecision(DecisionOutcome.Unavailable, permission, null, "authorization context unavailable");
        }
        catch (SubjectRejectedException)
        {
            return new AuthorizationDecision(DecisionOutcome.SubjectInactive, permission, null, "subject rejected");
        }

        if (!context.IsActive)
            return new AuthorizationDecision(DecisionOutcome.SubjectInactive, permission, context.Version, "user or tenant inactive");

        var granted = definition.Kind == PermissionKind.Access
            ? context.Has(definition.Code)
            : context.Has(module.AccessPermission) && context.Has(definition.Code);
        return granted
            ? new AuthorizationDecision(DecisionOutcome.Granted, permission, context.Version, "granted")
            : new AuthorizationDecision(DecisionOutcome.Denied, permission, context.Version,
                definition.Kind == PermissionKind.Action && !context.Has(module.AccessPermission) ? "no module access" : "not granted");
    }

    private Task<AuthorizationContextSnapshot> LoadAsync(TimeSpan maxVersionAge, CancellationToken cancellationToken)
    {
        var http = _http.HttpContext;
        var user = http?.User;
        if (user?.Identity?.IsAuthenticated != true)
            return Task.FromException<AuthorizationContextSnapshot>(new SubjectRejectedException("Not authenticated."));

        var tenantId = user.FindFirst("tenant_id")?.Value ?? string.Empty;
        _ = Guid.TryParse(user.FindFirst("sub")?.Value, out var userId);
        var header = http!.Request.Headers.Authorization.ToString();
        var token = header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header[7..].Trim() : string.Empty;
        return _provider.GetAsync(tenantId, userId, token, maxVersionAge, cancellationToken);
    }
}
