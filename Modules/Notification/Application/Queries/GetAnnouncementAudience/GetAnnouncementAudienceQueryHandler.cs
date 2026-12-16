using Modules.Notification.Application.Services;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using MediatR;
using Modules.Notification.Authorization;
using Modules.Notification.Contracts;

namespace Modules.Notification.Application.Queries.GetAnnouncementAudience
{
    public class GetAnnouncementAudienceQueryHandler : IRequestHandler<GetAnnouncementAudienceQuery, AudienceOptionsDto>
    {
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly IPermissionService _permissions;

        public GetAnnouncementAudienceQueryHandler(ICurrentUserService currentUser, IUserDirectory directory, IPermissionService permissions)
        {
            _currentUser = currentUser;
            _directory = directory;
            _permissions = permissions;
        }

        public async Task<AudienceOptionsDto> Handle(GetAnnouncementAudienceQuery request, CancellationToken cancellationToken)
        {
            await _permissions.EnsureAsync(NotificationAuthorizationCatalog.AnnouncementView, AnnouncementRules.AdminOnly, cancellationToken);
            var admin = await _currentUser.GetAsync(cancellationToken);
            var roles = await _directory.GetRolesAsync(admin.TenantId, cancellationToken);
            var users = await _directory.GetAllAsync(admin.TenantId, cancellationToken);
            return new AudienceOptionsDto(roles, users);
        }
    }
}
