using BuildingBlocks.Models;
using BuildingBlocks.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Authorization.Enforcement;

/// <summary>
/// The second check of a high-risk operation (D8): <see cref="HighRiskOperationFilter"/> checks the permission before
/// the action and registers it here; the unit of work calls this right before it saves, so the permission is
/// confirmed with the Auth service (V = 0) once more. If it was revoked meanwhile, nothing is saved.
/// </summary>
public sealed class HighRiskCommitCheck : ICommitCheck
{
    private readonly IRequestAuthorization _authorization;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<HighRiskCommitCheck> _logger;
    private readonly List<string> _permissions = new();
    private readonly List<(string Permission, Guid OrgUnitId)> _inUnits = new();

    public HighRiskCommitCheck(IRequestAuthorization authorization, IHttpContextAccessor http, ILogger<HighRiskCommitCheck> logger)
    {
        _authorization = authorization;
        _http = http;
        _logger = logger;
    }

    /// <summary>The permissions to confirm again before the request's changes are saved.</summary>
    public IReadOnlyList<string> Required => _permissions;

    public void Require(string permission)
    {
        if (!_permissions.Contains(permission)) _permissions.Add(permission);
    }

    /// <summary>
    /// A high-risk permission used for the data of one unit (HR extension): confirmed again for that unit, so a
    /// role revoked in that unit stops the save even when the permission is still held in another one.
    /// </summary>
    public void RequireInUnit(string permission, Guid orgUnitId)
    {
        if (!_inUnits.Contains((permission, orgUnitId))) _inUnits.Add((permission, orgUnitId));
    }

    public async Task EnsureCanCommitAsync(CancellationToken cancellationToken = default)
    {
        var checks = _permissions.Select(p => (Permission: p, OrgUnitId: (Guid?)null))
            .Concat(_inUnits.Select(c => (c.Permission, OrgUnitId: (Guid?)c.OrgUnitId)));
        foreach (var (permission, orgUnitId) in checks)
        {
            var decision = await _authorization.EvaluateInUnitAsync(permission, orgUnitId, confirmVersionNow: true, cancellationToken);
            if (!decision.IsGranted)
            {
                _logger.LogWarning("High-risk {Permission} not saved: no longer allowed before commit ({Outcome}, version {Version}).",
                    permission, decision.Outcome, decision.Version);
                throw decision.Outcome switch
                {
                    DecisionOutcome.Unavailable => new AuthorizationUnavailableException("Authorization is temporarily unavailable."),
                    DecisionOutcome.SubjectInactive => new UnauthorizedAccessException("Unauthorized access."),
                    _ => new OperationNotAllowedException(),
                };
            }

            var user = _http.HttpContext?.User;
            _logger.LogInformation("High-risk {Permission} committed for user {UserId} in tenant {TenantId} under policy version {Version}.",
                permission, user?.FindFirst("sub")?.Value, user?.FindFirst("tenant_id")?.Value, decision.Version);
        }
    }
}
