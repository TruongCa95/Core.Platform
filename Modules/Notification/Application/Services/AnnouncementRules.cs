using BuildingBlocks.Helpers;
using BuildingBlocks.Identity;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Modules.Notification.Contracts;

namespace Modules.Notification.Application.Services
{
    /// <summary>Limits, audience resolution and mapping shared by the announcement commands and queries.</summary>
    public static class AnnouncementRules
    {
        public const string NotificationType = "ANNOUNCEMENT";
        public const int MaxTitleLength = 200;
        // The message is HTML from the editor, so the cap is on the markup; the visible text has its own cap.
        public const int MaxHtmlLength = 20000;
        public const int MaxTextLength = 5000;
        public const string AdminOnly = "Chỉ admin mới được quản lý thông báo.";

        public static readonly string[] AudienceTypes = { "All", "Roles", "Users" };

        /// <summary>
        /// The people an audience means right now: everyone enabled in the tenant, the holders of the chosen roles, or
        /// the chosen users (limited to the tenant).
        /// </summary>
        public static async Task<(AnnouncementAudience Audience, List<string> Roles, List<Guid> UserIds, IReadOnlyList<DirectoryUser> Recipients)> ResolveAudienceAsync(
            IUserDirectory directory, string tenantId, AudienceDto? audience, CancellationToken cancellationToken)
        {
            var type = audience?.Type ?? string.Empty;
            if (type.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                return (AnnouncementAudience.All, new(), new(), await directory.GetAllAsync(tenantId, cancellationToken));
            }

            if (type.Equals("Roles", StringComparison.OrdinalIgnoreCase))
            {
                var roles = (audience!.Roles ?? Array.Empty<string>()).Where(r => !string.IsNullOrWhiteSpace(r)).Select(r => r.Trim()).Distinct().ToList();
                if (roles.Count == 0) throw new ArgumentException("Hãy chọn ít nhất một bộ phận nhận thông báo.");
                return (AnnouncementAudience.Roles, roles, new(), await directory.GetByRolesAsync(tenantId, roles, cancellationToken));
            }

            if (type.Equals("Users", StringComparison.OrdinalIgnoreCase))
            {
                var ids = (audience!.UserIds ?? Array.Empty<Guid>()).Distinct().ToList();
                if (ids.Count == 0) throw new ArgumentException("Hãy chọn ít nhất một người nhận thông báo.");
                return (AnnouncementAudience.Users, new(), ids, await directory.GetByIdsAsync(tenantId, ids, cancellationToken));
            }

            throw new ArgumentException("Đối tượng nhận thông báo không hợp lệ.");
        }

        public static AnnouncementDto ToDto(Announcement a, int readCount) => new(
            a.Id, a.Title, a.Message, a.Audience.ToString(),
            a.AudienceRoles.Split(',', StringSplitOptions.RemoveEmptyEntries),
            a.AudienceUserIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Length,
            a.SendEmail, a.RecipientCount, readCount, a.CreatedBy,
            a.CreatedDate.AsUtc());
    }
}
