using MediatR;
using Modules.Notification.Contracts;

namespace Modules.Notification.Application.Queries.GetAnnouncementAudience
{
    /// <summary>Roles and users of the tenant that can be picked as an announcement's audience.</summary>
    public class GetAnnouncementAudienceQuery : IRequest<AudienceOptionsDto>
    {
    }
}
