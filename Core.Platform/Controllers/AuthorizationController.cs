using BuildingBlocks.Authorization.Enforcement;
using Microsoft.AspNetCore.Mvc;

namespace Core.Platform.Controllers;

/// <summary>
/// What the signed-in user may do, for the frontend's menus and buttons (D5: served by this API, from the same
/// context the backend enforces). Display only: every business call is checked on its own.
/// </summary>
[ApiController]
[AuthenticatedEndpoint]
[Route("api/authorization")]
public sealed class AuthorizationController : ControllerBase
{
    private readonly IPermissionService _permissions;
    public AuthorizationController(IPermissionService permissions) => _permissions = permissions;

    /// <param name="Permissions">Held tenant-wide.</param>
    /// <param name="UnitPermissions">Unit id → the codes held only in that unit and its sub-units (a unit-scopable permission, shown for the unit picker and buttons).</param>
    public sealed record MeResponse(
        long PolicyVersion, IReadOnlyList<string> Permissions, IReadOnlyDictionary<Guid, IReadOnlyList<string>> UnitPermissions);

    [HttpGet("me")]
    public async Task<ActionResult<MeResponse>> GetMe(CancellationToken cancellationToken)
    {
        var (permissions, version) = await _permissions.GetEffectiveAsync(cancellationToken);
        var byUnit = await _permissions.GetEffectiveByUnitAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(new MeResponse(version, permissions, byUnit));
    }
}
