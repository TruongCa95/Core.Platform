using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modules.Notification.Application;

namespace Modules.Notification.Api
{
    /// <summary>Admin: send announcements to everyone, to some roles or to chosen users, and review what was sent.</summary>
    [ApiController]
    [Authorize]
    [Route("api/Announcements")]
    public class AnnouncementsController : ControllerBase
    {
        private readonly IAnnouncementService _service;

        public AnnouncementsController(IAnnouncementService service) => _service = service;

        /// <summary>Roles and users that can be picked as the audience.</summary>
        [HttpGet("audience")]
        public async Task<ActionResult<AudienceOptionsDto>> GetAudience(CancellationToken cancellationToken)
            => Ok(await _service.GetAudienceOptionsAsync(cancellationToken));

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<AnnouncementDto>>> GetHistory(CancellationToken cancellationToken)
            => Ok(await _service.GetHistoryAsync(cancellationToken));

        [HttpPost]
        public async Task<ActionResult<AnnouncementDto>> Create([FromBody] CreateAnnouncementRequest request, CancellationToken cancellationToken)
            => Ok(await _service.CreateAsync(request, cancellationToken));

        /// <summary>Recall: removes the announcement and the notification every recipient received.</summary>
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Recall([FromRoute] Guid id, CancellationToken cancellationToken)
            => await _service.RecallAsync(id, cancellationToken) ? Ok(true) : NotFound();
    }
}
