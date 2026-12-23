using Domain.Entities;

namespace Domain.Entities.TimeSheet
{
    /// <summary>An in-app notification addressed to one user.</summary>
    public class AppNotification : BaseEntity
    {
        public Guid RecipientUserId { get; set; }

        /// <summary>Machine readable kind, e.g. TIMESHEET_LOCKED, TIMESHEET_SUBMITTED, TIMESHEET_REOPENED.</summary>
        public string Type { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        /// <summary>Month the notification is about, so the UI can open the right timesheet.</summary>
        public int? Year { get; set; }

        public int? Month { get; set; }

        /// <summary>Teacher the notification is about (set on "submitted" notices sent to admins).</summary>
        public Guid? TeacherId { get; set; }

        /// <summary>Set when the notification came from an admin announcement; lets the admin recall it.</summary>
        public Guid? AnnouncementId { get; set; }

        /// <summary>Page of the app the bell opens for this notification (a path from the app's own menu), or null.</summary>
        public string? TargetRoute { get; set; }

        /// <summary>Query string of that page (for example the tab and week), without the leading question mark.</summary>
        public string? TargetQuery { get; set; }

        public bool IsRead { get; set; }
    }
}
