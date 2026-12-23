using BuildingBlocks.Identity;
using BuildingBlocks.Messages;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Behaviors
{
    /// <summary>
    /// Tenant isolation of references to units: every unit id a command names (<see cref="IReferencesOrgUnits"/>)
    /// must be an active unit of the caller's own tenant whose type may own data (D1-14) (the directory is limited to the tenant), so a request body
    /// cannot attach this tenant's classes or employees to another tenant's unit, or to a unit that was closed.
    /// </summary>
    public sealed class OrgUnitReferenceBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        private readonly IServiceProvider _services;

        public OrgUnitReferenceBehavior(IServiceProvider services) => _services = services;

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            if (request is IReferencesOrgUnits referencing)
            {
                var ids = referencing.ReferencedOrgUnitIds().OfType<Guid>().Where(id => id != Guid.Empty).Distinct().ToList();
                if (ids.Count > 0)
                {
                    var tenant = _services.GetRequiredService<ITenantContext>().TenantId;
                    if (string.IsNullOrWhiteSpace(tenant)) throw new OperationNotAllowedException(SharedMessages.TenantUnknown);
                    var usable = (await _services.GetRequiredService<IUserDirectory>().GetOrgUnitsAsync(tenant, cancellationToken))
                        .Where(c => c.IsActive && c.CanOwnData).Select(c => c.Id).ToHashSet();
                    if (ids.Any(id => !usable.Contains(id))) throw new ArgumentException(SharedMessages.OrgUnitUnusable);
                }
            }
            return await next();
        }
    }
}
