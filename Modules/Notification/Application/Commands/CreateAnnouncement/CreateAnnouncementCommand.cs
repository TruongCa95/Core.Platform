using MediatR;
using Modules.Notification.Contracts;

namespace Modules.Notification.Application.Commands.CreateAnnouncement
{
    /// <summary>Sends an announcement (HTML from the editor) to its audience, in the app and optionally by email.</summary>
    public class CreateAnnouncementCommand : IRequest<AnnouncementDto>
    {
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public AudienceDto? Audience { get; set; }
        public bool SendEmail { get; set; }
    }
}
