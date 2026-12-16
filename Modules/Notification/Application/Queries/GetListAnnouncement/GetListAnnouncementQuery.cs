using MediatR;
using Modules.Notification.Contracts;

namespace Modules.Notification.Application.Queries.GetListAnnouncement
{
    /// <summary>The tenant's latest announcements (up to 200), newest first, with how many recipients read each.</summary>
    public class GetListAnnouncementQuery : IRequest<List<AnnouncementDto>>
    {
    }
}
