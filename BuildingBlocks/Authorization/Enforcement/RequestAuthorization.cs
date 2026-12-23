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

    /// <summary>
    /// Like <see cref="EvaluateAsync"/>, but a unit-scopable permission is also granted when held in
    /// <paramref name="orgUnitId"/>, or with <paramref name="orgUnitId"/> null in at least one unit (HR extension).
    /// The default (for doubles) is the tenant-wide decision.
    /// </summary>
    Task<AuthorizationDecision> EvaluateInUnitAsync(string permission, Guid? orgUnitId, bool confirmVersionNow = false,
        CancellationToken cancellationToken = default) => EvaluateAsync(permission, confirmVersionNow, cancellationToken);

    /// <summary>
    /// Where the caller may use the permission: <see cref="UnitScope.All"/> when granted tenant-wide, else the units
    /// it is held in (unit-scopable codes only). Throws like <see cref="PermissionService.HasAsync"/> when there is no
    /// usable context. The default (for doubles) derives it from the tenant-wide decision.
    /// </summary>
    async Task<(AuthorizationDecision Decision, UnitScope Scope)> GetScopeAsync(string permission, bool confirmVersionNow = false,
        CancellationToken cancellationToken = default)
    {
        var decision = await EvaluateAsync(permission, confirmVersionNow, cancellationToken);
        return (decision, decision.IsGranted ? UnitScope.All : UnitScope.None);
    }

    /// <summary>The current context itself (for /api/authorization/me). Throws like the provider.</summary>
    Task<AuthorizationContextSnapshot> GetContextAsync(CancellationToken cancellationToken = default);
}

/// <summary>Scoped: one context per request unless a fresh version is demanded.</summary>
public sealed class RequestAuthorization : IRequestAuthorization
{
    /// <summary>The reason of a decision granted only through a role held in a unit.</summary>
    public const string GrantedInUnit = "granted in center";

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

    public async Task<AuthorizationDecision> EvaluateAsync(string permission, bool confirmVersionNow = false, CancellationToken cancellationToken = default) =>
        (await DecideAsync(permission, confirmVersionNow, cancellationToken)).Decision;

    public async Task<AuthorizationDecision> EvaluateInUnitAsync(string permission, Guid? orgUnitId, bool confirmVersionNow = false,
        CancellationToken cancellationToken = default)
    {
        var (decision, scope) = await DecideAsync(permission, confirmVersionNow, cancellationToken);
        if (decision.IsGranted || decision.Outcome != DecisionOutcome.Denied) return decision;
        var inCenter = orgUnitId == null ? !scope.IsNone : scope.Includes(orgUnitId);
        return inCenter ? decision with { Outcome = DecisionOutcome.Granted, Reason = GrantedInUnit } : decision;
    }

    public Task<(AuthorizationDecision Decision, UnitScope Scope)> GetScopeAsync(string permission, bool confirmVersionNow = false,
        CancellationToken cancellationToken = default) => DecideAsync(permission, confirmVersionNow, cancellationToken);

    /// <summary>
    /// The tenant-wide decision, and the scope: All when granted tenant-wide, else the units where the code (and, for
    /// an action, its module's access) is held, tenant-wide or in that unit.
    /// </summary>
    private async Task<(AuthorizationDecision Decision, UnitScope Scope)> DecideAsync(string permission, bool confirmVersionNow,
        CancellationToken cancellationToken)
    {
        var definition = _catalog.FindPermission(permission);
        var module = definition == null ? null : _catalog.FindModule(definition.ModuleCode);
        if (definition == null || module == null)
            return (new AuthorizationDecision(DecisionOutcome.Denied, permission, null, "unknown permission"), UnitScope.None);

        AuthorizationContextSnapshot context;
        try
        {
            context = confirmVersionNow
                ? await LoadAsync(TimeSpan.Zero, cancellationToken)
                : await GetContextAsync(cancellationToken);
        }
        catch (AuthorizationUnavailableException)
        {
            return (new AuthorizationDecision(DecisionOutcome.Unavailable, permission, null, "authorization context unavailable"), UnitScope.None);
        }
        catch (SubjectRejectedException)
        {
            return (new AuthorizationDecision(DecisionOutcome.SubjectInactive, permission, null, "subject rejected"), UnitScope.None);
        }

        if (!context.IsActive)
            return (new AuthorizationDecision(DecisionOutcome.SubjectInactive, permission, context.Version, "user or tenant inactive"), UnitScope.None);

        var granted = definition.Kind == PermissionKind.Access
            ? context.Has(definition.Code)
            : context.Has(module.AccessPermission) && context.Has(definition.Code);
        if (granted)
            return (new AuthorizationDecision(DecisionOutcome.Granted, permission, context.Version, "granted"), UnitScope.All);

        var denied = new AuthorizationDecision(DecisionOutcome.Denied, permission, context.Version,
            definition.Kind == PermissionKind.Action && !context.Has(module.AccessPermission) ? "no module access" : "not granted");
        if (!definition.IsUnitScopable) return (denied, UnitScope.None);
        var centers = context.Units.Keys.Where(center => definition.Kind == PermissionKind.Access
            ? context.HasIn(definition.Code, center)
            : context.HasIn(module.AccessPermission, center) && context.HasIn(definition.Code, center));
        return (denied, UnitScope.Of(centers));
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
