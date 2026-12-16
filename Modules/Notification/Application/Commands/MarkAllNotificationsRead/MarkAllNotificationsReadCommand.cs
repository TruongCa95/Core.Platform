using MediatR;

namespace Modules.Notification.Application.Commands.MarkAllNotificationsRead
{
    /// <summary>Marks all of the caller's unread notifications as read; returns how many there were.</summary>
    public class MarkAllNotificationsReadCommand : IRequest<int>
    {
    }
}
