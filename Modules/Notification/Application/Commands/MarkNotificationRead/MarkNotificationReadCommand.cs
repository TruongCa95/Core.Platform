using MediatR;

namespace Modules.Notification.Application.Commands.MarkNotificationRead
{
    /// <summary>Marks one of the caller's own notifications as read; false when it is not theirs or does not exist.</summary>
    public class MarkNotificationReadCommand : IRequest<bool>
    {
        public Guid Id { get; set; }

        public MarkNotificationReadCommand(Guid id)
        {
            Id = id;
        }
    }
}
