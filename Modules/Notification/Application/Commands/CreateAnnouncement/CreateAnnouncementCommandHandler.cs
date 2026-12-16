using Modules.Notification.Application.Services;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Domain.Entities.TimeSheet;
using Domain.Repositories;
using MediatR;
using Modules.Notification.Authorization;
using Modules.Notification.Contracts;
using static Modules.Notification.Application.Services.AnnouncementRules;

namespace Modules.Notification.Application.Commands.CreateAnnouncement
{
    public class CreateAnnouncementCommandHandler : IRequestHandler<CreateAnnouncementCommand, AnnouncementDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly INotificationService _notifications;
        private readonly IPermissionService _permissions;

        public CreateAnnouncementCommandHandler(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IUserDirectory directory, INotificationService notifications, IPermissionService permissions)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _directory = directory;
            _notifications = notifications;
            _permissions = permissions;
        }

        public async Task<AnnouncementDto> Handle(CreateAnnouncementCommand request, CancellationToken cancellationToken)
        {
            await _permissions.EnsureAsync(NotificationAuthorizationCatalog.AnnouncementSend, AdminOnly, cancellationToken);
            var admin = await _currentUser.GetAsync(cancellationToken);
            var title = request.Title.Trim();

            // The editor sends HTML that every recipient will see (and receive by email), so it is cleaned here and
            // only the cleaned version is stored: scripts, event handlers and unsafe links never leave this handler.
            // The validator checked the raw input; the limits on what is left are checked on the cleaned version.
            var message = AnnouncementHtml.Sanitize(request.Message);
            var text = AnnouncementHtml.PlainText(message);
            if (text.Length == 0) throw new ArgumentException("Vui lòng nhập tiêu đề và nội dung thông báo.");
            if (text.Length > MaxTextLength || message.Length > MaxHtmlLength)
                throw new ArgumentException($"Tiêu đề tối đa {MaxTitleLength} ký tự, nội dung tối đa {MaxTextLength} ký tự.");

            var (audience, roles, userIds, recipients) = await ResolveAudienceAsync(_directory, admin.TenantId, request.Audience, cancellationToken);
            if (recipients.Count == 0) throw new ArgumentException("Không có người nhận nào phù hợp với đối tượng đã chọn.");

            var announcement = new Announcement
            {
                TenantId = admin.TenantId,
                Title = title,
                Message = message,
                Audience = audience,
                AudienceRoles = string.Join(",", roles),
                AudienceUserIds = string.Join(",", userIds),
                SendEmail = request.SendEmail,
                RecipientCount = recipients.Count,
                CreatedBy = admin.Username,
                UpdatedBy = admin.Username,
            };
            await _unitOfWork.Announcements.AddAsync(announcement);

            await _notifications.NotifyAsync(recipients,
                new NotificationMessage(NotificationType, title, message, AnnouncementId: announcement.Id, SendEmail: request.SendEmail, IsHtml: true),
                cancellationToken);
            await _unitOfWork.CompleteAsync();

            return ToDto(announcement, 0);
        }
    }
}
