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
}

public sealed class PermissionService : IPermissionService
{
    private readonly IRequestAuthorization _authorization;
    private readonly AuthorizationCatalog _catalog;

    public PermissionService(IRequestAuthorization authorization, AuthorizationCatalog catalog)
    {
        _authorization = authorization;
        _catalog = catalog;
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
