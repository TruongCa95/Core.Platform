using Modules.Notification.Application.Services;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using Domain.Repositories;
using MediatR;
using Modules.Notification.Authorization;

namespace Modules.Notification.Application.Commands.RecallAnnouncement
{
    public class RecallAnnouncementCommandHandler : IRequestHandler<RecallAnnouncementCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IPermissionService _permissions;

        public RecallAnnouncementCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IPermissionService permissions)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _permissions = permissions;
        }

        public async Task<bool> Handle(RecallAnnouncementCommand request, CancellationToken cancellationToken)
        {
            await _permissions.EnsureAsync(NotificationAuthorizationCatalog.AnnouncementRecall, AnnouncementRules.AdminOnly, cancellationToken);
            var admin = await _currentUser.GetAsync(cancellationToken);
            var announcement = await _unitOfWork.Announcements.GetOne(a => a.Id == request.Id && a.TenantId == admin.TenantId);
            if (announcement == null) return false;

            var delivered = await _unitOfWork.Notifications.GetListByConditionAsync(n => n.AnnouncementId == request.Id);
            if (delivered.Count > 0)
            {
                await _unitOfWork.Notifications.DeleteByIdsAsync(delivered.Select(n => n.Id));
            }
            await _unitOfWork.Announcements.DeleteAsync(request.Id);
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
