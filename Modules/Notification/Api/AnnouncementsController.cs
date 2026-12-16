using BuildingBlocks.Security;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modules.Notification.Application.Commands.CreateAnnouncement;
using Modules.Notification.Application.Commands.RecallAnnouncement;
using Modules.Notification.Application.Queries.GetAnnouncementAudience;
using Modules.Notification.Application.Queries.GetListAnnouncement;
using Modules.Notification.Authorization;
using Modules.Notification.Contracts;

namespace Modules.Notification.Api
{
    /// <summary>Admin: send announcements to everyone, to some roles or to chosen users, and review what was sent.</summary>
    [ApiController]
    [Authorize]
    [Route("api/Announcements")]
    public class AnnouncementsController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;

        public AnnouncementsController(ICommandRunner command, IQueryRunner query)
        {
            _command = command;
            _query = query;
        }

        /// <summary>Roles and users that can be picked as the audience.</summary>
        [HttpGet("audience")]
        [HasPermission(NotificationAuthorizationCatalog.AnnouncementView)]
        public async Task<ActionResult<AudienceOptionsDto>> GetAudience()
        {
            var result = await _query.Send(new GetAnnouncementAudienceQuery());
            return Ok(result);
        }

        [HttpGet]
        [HasPermission(NotificationAuthorizationCatalog.AnnouncementView)]
        public async Task<ActionResult<List<AnnouncementDto>>> GetHistory()
        {
            var result = await _query.Send(new GetListAnnouncementQuery());
            return Ok(result ?? new List<AnnouncementDto>());
        }

        [HttpPost]
        [HasPermission(NotificationAuthorizationCatalog.AnnouncementSend)]
        public async Task<ActionResult<AnnouncementDto>> Create([FromBody] CreateAnnouncementCommand command)
        {
            var result = await _command.Send(command);
            return Ok(result);
        }

        /// <summary>Recall: removes the announcement and the notification every recipient received.</summary>
        [HttpDelete("{id:guid}")]
        [HasPermission(NotificationAuthorizationCatalog.AnnouncementRecall)]
        public async Task<IActionResult> Recall([FromRoute] Guid id)
        {
            var result = await _command.Send(new RecallAnnouncementCommand(id));
            return result ? Ok(true) : NotFound();
        }
    }
}
