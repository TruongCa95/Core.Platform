using MediatR;

namespace Modules.Notification.Application.Commands.RecallAnnouncement
{
    /// <summary>Removes the announcement and the notification every recipient received.</summary>
    public class RecallAnnouncementCommand : IRequest<bool>
    {
        public Guid Id { get; set; }

        public RecallAnnouncementCommand(Guid id)
        {
            Id = id;
        }
    }
}
