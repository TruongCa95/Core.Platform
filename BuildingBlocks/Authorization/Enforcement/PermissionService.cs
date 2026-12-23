using BuildingBlocks.Authorization.Catalog;
using BuildingBlocks.Models;

namespace BuildingBlocks.Authorization.Enforcement;

/// <summary>
/// Permission checks inside services (e.g. "may this caller edit a locked month?"), answered from the Auth service's
/// versioned context only: no service decides from a role name.
/// </summary>
public interface IPermissionService
{
    /// <exception cref="AuthorizationUnavailableException">No current context (503).</exception>
    /// <exception cref="UnauthorizedAccessException">The user or tenant is no longer active (401).</exception>
    Task<bool> HasAsync(string permission, CancellationToken cancellationToken = default);

    /// <summary>Throws <see cref="TimesheetLockedException"/> (403, with <paramref name="deniedMessage"/>) unless granted.</summary>
    Task EnsureAsync(string permission, string deniedMessage, CancellationToken cancellationToken = default);

    /// <summary>
    /// Every catalog permission the caller holds (an action only together with its module's access), with the policy
    /// version it came from. For the frontend only; the backend checks every call itself.
    /// </summary>
    Task<(IReadOnlyList<string> Permissions, long Version)> GetEffectiveAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Where the caller may use <paramref name="permission"/> (HR extension): <see cref="UnitScope.All"/> tenant-wide,
    /// else the units it is held in. Throws like <see cref="HasAsync"/>. The default (for doubles) is all-or-nothing.
    /// </summary>
    async Task<UnitScope> GetScopeAsync(string permission, CancellationToken cancellationToken = default) =>
        await HasAsync(permission, cancellationToken) ? UnitScope.All : UnitScope.None;

    /// <summary>
    /// Refuses (403, <see cref="OperationNotAllowedException"/>) a change to data of <paramref name="orgUnitId"/> (null:
    /// data without a unit, which needs the permission tenant-wide) outside the caller's scope. A high-risk
    /// permission is confirmed again for that unit right before the save.
    /// </summary>
    async Task EnsureInScopeAsync(string permission, Guid? orgUnitId, CancellationToken cancellationToken = default)
    {
        if (!(await GetScopeAsync(permission, cancellationToken)).Includes(orgUnitId)) throw new OperationNotAllowedException();
    }

    /// <summary>Unit id → the catalog permissions the caller holds only there (for the frontend, like <see cref="GetEffectiveAsync"/>).</summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<string>>> GetEffectiveByUnitAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyList<string>>>(new Dictionary<Guid, IReadOnlyList<string>>());
}

public sealed class PermissionService : IPermissionService
{
    private readonly IRequestAuthorization _authorization;
    private readonly AuthorizationCatalog _catalog;
    private readonly HighRiskCommitCheck _commitCheck;

    public PermissionService(IRequestAuthorization authorization, AuthorizationCatalog catalog, HighRiskCommitCheck commitCheck)
    {
        _authorization = authorization;
        _catalog = catalog;
        _commitCheck = commitCheck;
    }

    public async Task<UnitScope> GetScopeAsync(string permission, CancellationToken cancellationToken = default)
    {
        var (decision, scope) = await _authorization.GetScopeAsync(permission, cancellationToken: cancellationToken);
        return decision.Outcome switch
        {
            DecisionOutcome.Granted or DecisionOutcome.Denied => scope,
            DecisionOutcome.SubjectInactive => throw new UnauthorizedAccessException("The user or tenant is no longer active."),
            _ => throw new AuthorizationUnavailableException("The authorization context is unavailable.")
        };
    }

    public async Task EnsureInScopeAsync(string permission, Guid? orgUnitId, CancellationToken cancellationToken = default)
    {
        var scope = await GetScopeAsync(permission, cancellationToken);
        if (!scope.Includes(orgUnitId)) throw new OperationNotAllowedException();
        if (!scope.IsAll && orgUnitId.HasValue && _catalog.FindPermission(permission)?.IsHighRisk == true)
            _commitCheck.RequireInUnit(permission, orgUnitId.Value);
    }

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<string>>> GetEffectiveByUnitAsync(CancellationToken cancellationToken = default)
    {
        AuthorizationContextSnapshot context;
        try
        {
            context = await _authorization.GetContextAsync(cancellationToken);
        }
        catch (SubjectRejectedException)
        {
            throw new UnauthorizedAccessException("The user or tenant is no longer active.");
        }
        if (!context.IsActive) throw new UnauthorizedAccessException("The user or tenant is no longer active.");

        var result = new Dictionary<Guid, IReadOnlyList<string>>();
        foreach (var center in context.Units.Keys)
        {
            // Unit-scopable codes held there (tenant-wide ones are already in GetEffectiveAsync), an action only with
            // its module's access in that unit or tenant-wide.
            var held = _catalog.Permissions
                .Where(p => p.IsUnitScopable && !context.Has(p.Code) && context.HasIn(p.Code, center)
                            && (p.Kind == PermissionKind.Access || context.HasIn(_catalog.FindModule(p.ModuleCode)!.AccessPermission, center)))
                .Select(p => p.Code).OrderBy(c => c, StringComparer.Ordinal).ToList();
            if (held.Count > 0) result[center] = held;
        }
        return result;
    }

    public async Task<bool> HasAsync(string permission, CancellationToken cancellationToken = default)
    {
        var decision = await _authorization.EvaluateAsync(permission, cancellationToken: cancellationToken);
        return decision.Outcome switch
        {
            DecisionOutcome.Granted => true,
            DecisionOutcome.Denied => false,
            DecisionOutcome.SubjectInactive => throw new UnauthorizedAccessException("The user or tenant is no longer active."),
            _ => throw new AuthorizationUnavailableException("The authorization context is unavailable.")
        };
    }

    public async Task EnsureAsync(string permission, string deniedMessage, CancellationToken cancellationToken = default)
    {
        if (!await HasAsync(permission, cancellationToken)) throw new TimesheetLockedException(deniedMessage);
    }

    public async Task<(IReadOnlyList<string> Permissions, long Version)> GetEffectiveAsync(CancellationToken cancellationToken = default)
    {
        AuthorizationContextSnapshot context;
        try
        {
            context = await _authorization.GetContextAsync(cancellationToken);
        }
        catch (SubjectRejectedException)
        {
            throw new UnauthorizedAccessException("The user or tenant is no longer active.");
        }
        if (!context.IsActive) throw new UnauthorizedAccessException("The user or tenant is no longer active.");

        // Only codes this application implements, and an action only together with its module's access.
        var held = _catalog.Permissions
            .Where(p => context.Has(p.Code)
                        && (p.Kind == PermissionKind.Access || context.Has(_catalog.FindModule(p.ModuleCode)!.AccessPermission)))
            .Select(p => p.Code).OrderBy(c => c, StringComparer.Ordinal).ToList();
        return (held, context.Version);
    }
}
