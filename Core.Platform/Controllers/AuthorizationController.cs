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

    public sealed record MeResponse(long PolicyVersion, IReadOnlyList<string> Permissions);

    [HttpGet("me")]
    public async Task<ActionResult<MeResponse>> GetMe(CancellationToken cancellationToken)
    {
        var (permissions, version) = await _permissions.GetEffectiveAsync(cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(new MeResponse(version, permissions));
    }
}
