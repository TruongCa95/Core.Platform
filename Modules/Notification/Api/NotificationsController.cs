using BuildingBlocks.Authorization.Enforcement;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modules.Notification.Application.Commands.MarkAllNotificationsRead;
using Modules.Notification.Application.Commands.MarkNotificationRead;
using Modules.Notification.Application.Queries.GetMyNotifications;
using Modules.Notification.Contracts;

namespace Modules.Notification.Api
{
    /// <summary>
    /// The caller's own inbox: the bell's list, and marking notifications read. Every signed-in user has an inbox, so
    /// this needs no permission (only the baseline); the handlers only ever touch the caller's own notifications.
    /// </summary>
    [ApiController]
    [Authorize]
    [AuthenticatedEndpoint]
    [Route("api/Notifications")]
    public class NotificationsController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;

        public NotificationsController(ICommandRunner command, IQueryRunner query)
        {
            _command = command;
            _query = query;
        }

        /// <summary>The caller's latest notifications (newest first) and how many are unread.</summary>
        [HttpGet]
        public async Task<ActionResult<NotificationList>> GetMine([FromQuery] int take = 20)
        {
            var result = await _query.Send(new GetMyNotificationsQuery { Take = take });
            return Ok(result);
        }

        [HttpPost("{id:guid}/read")]
        public async Task<IActionResult> MarkRead([FromRoute] Guid id)
        {
            var result = await _command.Send(new MarkNotificationReadCommand(id));
            return result ? Ok(true) : NotFound();
        }

        [HttpPost("read-all")]
        public async Task<IActionResult> MarkAllRead()
        {
            var count = await _command.Send(new MarkAllNotificationsReadCommand());
            return Ok(count);
        }
    }
}
