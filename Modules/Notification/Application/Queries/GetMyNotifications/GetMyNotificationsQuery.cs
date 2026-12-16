using MediatR;
using Modules.Notification.Contracts;

namespace Modules.Notification.Application.Queries.GetMyNotifications
{
    /// <summary>The caller's latest notifications (newest first) and how many are unread.</summary>
    public class GetMyNotificationsQuery : IRequest<NotificationList>
    {
        public int Take { get; set; } = 20;
    }
}
