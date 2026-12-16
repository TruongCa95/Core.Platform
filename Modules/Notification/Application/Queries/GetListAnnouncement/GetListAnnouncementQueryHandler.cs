using Modules.Notification.Application.Services;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Notification.Authorization;
using Modules.Notification.Contracts;

namespace Modules.Notification.Application.Queries.GetListAnnouncement
{
    public class GetListAnnouncementQueryHandler : IRequestHandler<GetListAnnouncementQuery, List<AnnouncementDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IPermissionService _permissions;

        public GetListAnnouncementQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IPermissionService permissions)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _permissions = permissions;
        }

        public async Task<List<AnnouncementDto>> Handle(GetListAnnouncementQuery request, CancellationToken cancellationToken)
        {
            await _permissions.EnsureAsync(NotificationAuthorizationCatalog.AnnouncementView, AnnouncementRules.AdminOnly, cancellationToken);
            var admin = await _currentUser.GetAsync(cancellationToken);
            var announcements = await _unitOfWork.Announcements.GetAll()
                .Where(a => a.TenantId == admin.TenantId)
                .OrderByDescending(a => a.CreatedDate)
                .Take(200)
                .ToListAsync(cancellationToken);

            var ids = announcements.Select(a => (Guid?)a.Id).ToList();
            var readCounts = await _unitOfWork.Notifications.GetAll()
                .Where(n => n.AnnouncementId != null && ids.Contains(n.AnnouncementId) && n.IsRead)
                .GroupBy(n => n.AnnouncementId)
                .Select(g => new { Id = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken);

            return announcements
                .Select(a => AnnouncementRules.ToDto(a, readCounts.FirstOrDefault(r => r.Id == a.Id)?.Count ?? 0))
                .ToList();
        }
    }
}
