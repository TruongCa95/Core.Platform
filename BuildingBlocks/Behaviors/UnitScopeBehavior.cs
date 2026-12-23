using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Behaviors;

/// <summary>
/// Gives an <see cref="IUnitScopedRequest"/> the caller's scope for its permission (HR extension, Phase 1), and
/// refuses (403) any other request when the endpoint was opened only through a role held in a unit: such a caller may
/// use only handlers that limit their data to units.
/// </summary>
public sealed class UnitScopeBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IPermissionService _permissions;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<UnitScopeBehavior<TRequest, TResponse>> _logger;

    public UnitScopeBehavior(IPermissionService permissions, IHttpContextAccessor http,
        ILogger<UnitScopeBehavior<TRequest, TResponse>> logger)
    {
        _permissions = permissions;
        _http = http;
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (request is IUnitScopedRequest scoped)
        {
            scoped.Scope = await _permissions.GetScopeAsync(scoped.ScopePermission, cancellationToken);
        }
        else if (UnitScopeMarker.UnitScopedOnly(_http.HttpContext) is { } permission)
        {
            _logger.LogWarning("Refused {Request}: {Permission} is held only in units and the request is not unit-scoped.",
                typeof(TRequest).Name, permission);
            throw new OperationNotAllowedException();
        }
        return await next();
    }
}
