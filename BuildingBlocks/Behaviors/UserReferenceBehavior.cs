using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Behaviors
{
    /// <summary>
    /// Tenant isolation of references to users: every user id a command names (<see cref="IReferencesUsers"/>) must be a
    /// user of the caller's own tenant (the directory is limited to the tenant), so a request body cannot attach another
    /// tenant's teacher to this tenant's classes, sessions, schedules or tax profiles.
    /// </summary>
    public sealed class UserReferenceBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        public const string NotInTenantMessage =
            "Không tìm thấy giáo viên được chọn trong đơn vị của bạn (tài khoản có thể đã bị xóa). Hãy chọn giáo viên khác.";

        private readonly IServiceProvider _services;

        public UserReferenceBehavior(IServiceProvider services) => _services = services;

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            if (request is IReferencesUsers referencing)
            {
                var ids = referencing.ReferencedUserIds().OfType<Guid>().Where(id => id != Guid.Empty).Distinct().ToList();
                if (ids.Count > 0)
                {
                    // Resolved only now: commands that name no user never touch the directory.
                    var tenant = _services.GetRequiredService<ITenantContext>().TenantId;
                    if (string.IsNullOrWhiteSpace(tenant)) throw new OperationNotAllowedException("Không xác định được đơn vị của bạn.");
                    var directory = _services.GetRequiredService<IUserDirectory>();
                    foreach (var id in ids)
                    {
                        if (await directory.FindByIdAsync(tenant, id, cancellationToken) == null)
                            throw new ArgumentException(NotInTenantMessage);
                    }
                }
            }
            return await next();
        }
    }
}
