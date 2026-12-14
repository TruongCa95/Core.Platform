using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using BuildingBlocks.Notifications;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Modules.Notification.Application
{
    public sealed record AudienceDto(string Type, IReadOnlyList<string>? Roles, IReadOnlyList<Guid>? UserIds);

    public sealed record CreateAnnouncementRequest(string Title, string Message, AudienceDto Audience, bool SendEmail);

    public sealed record AnnouncementDto(
        Guid Id, string Title, string Message, string AudienceType, IReadOnlyList<string> AudienceRoles, int AudienceUserCount,
        bool SendEmail, int RecipientCount, int ReadCount, string CreatedBy, DateTime CreatedDate);

    public sealed record AudienceOptionsDto(IReadOnlyList<DirectoryRole> Roles, IReadOnlyList<DirectoryUser> Users);

    public interface IAnnouncementService
    {
        Task<AudienceOptionsDto> GetAudienceOptionsAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AnnouncementDto>> GetHistoryAsync(CancellationToken cancellationToken = default);
        Task<AnnouncementDto> CreateAsync(CreateAnnouncementRequest request, CancellationToken cancellationToken = default);
        Task<bool> RecallAsync(Guid id, CancellationToken cancellationToken = default);
    }

    /// <summary>Admin announcements: a message to everyone, to the holders of some roles, or to chosen users.</summary>
    public sealed class AnnouncementService : IAnnouncementService
    {
        public const string NotificationType = "ANNOUNCEMENT";
        private const int MaxTitleLength = 200;
        // The message is HTML from the editor, so the cap is on the markup; the visible text has its own cap.
        private const int MaxHtmlLength = 20000;
        private const int MaxTextLength = 5000;

        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly INotificationService _notifications;

        public AnnouncementService(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IUserDirectory directory, INotificationService notifications)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _directory = directory;
            _notifications = notifications;
        }

        public async Task<AudienceOptionsDto> GetAudienceOptionsAsync(CancellationToken cancellationToken = default)
        {
            var admin = await RequireAdminAsync(cancellationToken);
            var roles = await _directory.GetRolesAsync(admin.TenantId, cancellationToken);
            var users = await _directory.GetAllAsync(admin.TenantId, cancellationToken);
            return new AudienceOptionsDto(roles, users);
        }

        public async Task<IReadOnlyList<AnnouncementDto>> GetHistoryAsync(CancellationToken cancellationToken = default)
        {
            var admin = await RequireAdminAsync(cancellationToken);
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
                .Select(a => ToDto(a, readCounts.FirstOrDefault(r => r.Id == a.Id)?.Count ?? 0))
                .ToList();
        }

        public async Task<AnnouncementDto> CreateAsync(CreateAnnouncementRequest request, CancellationToken cancellationToken = default)
        {
            var admin = await RequireAdminAsync(cancellationToken);

            var title = (request.Title ?? string.Empty).Trim();
            if ((request.Message ?? string.Empty).Length > MaxHtmlLength * 2)
            {
                throw new ArgumentException("Nội dung thông báo quá dài.");
            }

            // The editor sends HTML that every recipient will see (and receive by email), so it is cleaned here and
            // only the cleaned version is stored: scripts, event handlers and unsafe links never leave this method.
            var message = AnnouncementHtml.Sanitize(request.Message);
            var text = AnnouncementHtml.PlainText(message);
            if (title.Length == 0 || text.Length == 0)
            {
                throw new ArgumentException("Vui lòng nhập tiêu đề và nội dung thông báo.");
            }
            if (title.Length > MaxTitleLength || text.Length > MaxTextLength || message.Length > MaxHtmlLength)
            {
                throw new ArgumentException($"Tiêu đề tối đa {MaxTitleLength} ký tự, nội dung tối đa {MaxTextLength} ký tự.");
            }

            var (audience, roles, userIds, recipients) = await ResolveAudienceAsync(admin.TenantId, request.Audience, cancellationToken);
            if (recipients.Count == 0)
            {
                throw new ArgumentException("Không có người nhận nào phù hợp với đối tượng đã chọn.");
            }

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

            return ToDto(announcement, 0);
        }

        public async Task<bool> RecallAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var admin = await RequireAdminAsync(cancellationToken);
            var announcement = await _unitOfWork.Announcements.GetOne(a => a.Id == id && a.TenantId == admin.TenantId);
            if (announcement == null) return false;

            var delivered = await _unitOfWork.Notifications.GetListByConditionAsync(n => n.AnnouncementId == id);
            if (delivered.Count > 0)
            {
                await _unitOfWork.Notifications.DeleteByIdsAsync(delivered.Select(n => n.Id));
            }
            await _unitOfWork.Announcements.DeleteAsync(id);
            return true;
        }

        private async Task<(AnnouncementAudience Audience, List<string> Roles, List<Guid> UserIds, IReadOnlyList<DirectoryUser> Recipients)> ResolveAudienceAsync(
            string tenantId, AudienceDto? audience, CancellationToken cancellationToken)
        {
            var type = audience?.Type ?? string.Empty;
            if (type.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                return (AnnouncementAudience.All, new(), new(), await _directory.GetAllAsync(tenantId, cancellationToken));
            }

            if (type.Equals("Roles", StringComparison.OrdinalIgnoreCase))
            {
                var roles = (audience!.Roles ?? Array.Empty<string>()).Where(r => !string.IsNullOrWhiteSpace(r)).Select(r => r.Trim()).Distinct().ToList();
                if (roles.Count == 0) throw new ArgumentException("Hãy chọn ít nhất một bộ phận nhận thông báo.");
                return (AnnouncementAudience.Roles, roles, new(), await _directory.GetByRolesAsync(tenantId, roles, cancellationToken));
            }

            if (type.Equals("Users", StringComparison.OrdinalIgnoreCase))
            {
                var ids = (audience!.UserIds ?? Array.Empty<Guid>()).Distinct().ToList();
                if (ids.Count == 0) throw new ArgumentException("Hãy chọn ít nhất một người nhận thông báo.");
                return (AnnouncementAudience.Users, new(), ids, await _directory.GetByIdsAsync(tenantId, ids, cancellationToken));
            }

            throw new ArgumentException("Đối tượng nhận thông báo không hợp lệ.");
        }

        private static AnnouncementDto ToDto(Announcement a, int readCount) => new(
            a.Id, a.Title, a.Message, a.Audience.ToString(),
            a.AudienceRoles.Split(',', StringSplitOptions.RemoveEmptyEntries),
            a.AudienceUserIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Length,
            a.SendEmail, a.RecipientCount, readCount, a.CreatedBy,
            DateTime.SpecifyKind(a.CreatedDate, DateTimeKind.Utc));

        private async Task<CurrentUser> RequireAdminAsync(CancellationToken cancellationToken)
        {
            var user = await _currentUser.GetAsync(cancellationToken);
            if (!user.IsPrivileged)
            {
                throw new TimesheetLockedException("Chỉ admin mới được quản lý thông báo.");
            }
            return user;
        }
    }
}
