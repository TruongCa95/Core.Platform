using Domain.Entities;
using Domain.Enums;

namespace Domain.Entities.TimeSheet
{
    /// <summary>
    /// A message an admin sent to a group of users. Each recipient gets an <see cref="AppNotification"/> that points
    /// back here, so the admin can see the history and recall (delete) the message from everyone.
    /// </summary>
    public class Announcement : BaseEntity
    {
        public string TenantId { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        public AnnouncementAudience Audience { get; set; } = AnnouncementAudience.All;

        /// <summary>Comma separated role codes when <see cref="Audience"/> is Roles.</summary>
        public string AudienceRoles { get; set; } = string.Empty;

        /// <summary>Comma separated user ids when <see cref="Audience"/> is Users.</summary>
        public string AudienceUserIds { get; set; } = string.Empty;

        public bool SendEmail { get; set; }

        public int RecipientCount { get; set; }
    }
}
