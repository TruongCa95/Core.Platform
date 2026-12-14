using BuildingBlocks.Identity;
using Domain.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Modules.Notification.Api
{
    [ApiController]
    [Authorize]
    [Route("api/Notifications")]
    public class NotificationsController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public NotificationsController(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public sealed record NotificationDto(Guid Id, string Type, string Title, string Message, int? Year, int? Month, Guid? TeacherId, bool IsRead, DateTime CreatedDate);

        public sealed record NotificationList(int UnreadCount, List<NotificationDto> Items);

        /// <summary>The caller's latest notifications (newest first) and how many are unread.</summary>
        [HttpGet]
        public async Task<ActionResult<NotificationList>> GetMine([FromQuery] int take = 20, CancellationToken cancellationToken = default)
        {
            var user = await _currentUser.GetAsync(cancellationToken);
            if (user.UserId is not Guid userId) return Ok(new NotificationList(0, new List<NotificationDto>()));

            var mine = _unitOfWork.Notifications.GetAll().Where(x => x.RecipientUserId == userId);
            var unread = await mine.CountAsync(x => !x.IsRead, cancellationToken);
            var items = await mine
                .OrderByDescending(x => x.CreatedDate)
                .Take(Math.Clamp(take, 1, 100))
                .Select(x => new NotificationDto(x.Id, x.Type, x.Title, x.Message, x.Year, x.Month, x.TeacherId, x.IsRead, x.CreatedDate))
                .ToListAsync(cancellationToken);
            // Values read back from MySQL have no kind; mark them UTC so the browser converts them correctly.
            items = items.Select(i => i with { CreatedDate = DateTime.SpecifyKind(i.CreatedDate, DateTimeKind.Utc) }).ToList();
            return Ok(new NotificationList(unread, items));
        }

        [HttpPost("{id:guid}/read")]
        public async Task<IActionResult> MarkRead([FromRoute] Guid id, CancellationToken cancellationToken)
        {
            var user = await _currentUser.GetAsync(cancellationToken);
            var row = await _unitOfWork.Notifications.GetOne(x => x.Id == id && x.RecipientUserId == user.UserId);
            if (row == null) return NotFound();
            if (!row.IsRead)
            {
                row.IsRead = true;
                await _unitOfWork.Notifications.UpdateAsync(row);
            }
            return Ok(true);
        }

        [HttpPost("read-all")]
        public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
        {
            var user = await _currentUser.GetAsync(cancellationToken);
            if (user.UserId is not Guid userId) return Ok(0);

            var unread = await _unitOfWork.Notifications.GetListByConditionAsync(x => x.RecipientUserId == userId && !x.IsRead);
            foreach (var row in unread) row.IsRead = true;
            if (unread.Count > 0) await _unitOfWork.Notifications.UpdateByIdsAsync(unread);
            return Ok(unread.Count);
        }
    }
}
