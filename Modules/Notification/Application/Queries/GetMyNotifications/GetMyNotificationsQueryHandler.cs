using BuildingBlocks.Helpers;
using BuildingBlocks.Identity;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Notification.Contracts;

namespace Modules.Notification.Application.Queries.GetMyNotifications
{
    public class GetMyNotificationsQueryHandler : IRequestHandler<GetMyNotificationsQuery, NotificationList>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetMyNotificationsQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<NotificationList> Handle(GetMyNotificationsQuery request, CancellationToken cancellationToken)
        {
            var user = await _currentUser.GetAsync(cancellationToken);
            if (user.UserId is not Guid userId) return new NotificationList(0, new List<NotificationDto>());

            var mine = _unitOfWork.Notifications.GetAll().Where(x => x.RecipientUserId == userId);
            var unread = await mine.CountAsync(x => !x.IsRead, cancellationToken);
            var items = await mine
                .OrderByDescending(x => x.CreatedDate)
                .Take(Math.Clamp(request.Take, 1, 100))
                .Select(x => new NotificationDto(x.Id, x.Type, x.Title, x.Message, x.Year, x.Month, x.TeacherId, x.IsRead, x.CreatedDate, x.TargetRoute, x.TargetQuery))
                .ToListAsync(cancellationToken);
            // Values read back from MySQL have no kind; mark them UTC so the browser converts them correctly.
            items = items.Select(i => i with { CreatedDate = i.CreatedDate.AsUtc() }).ToList();
            return new NotificationList(unread, items);
        }
    }
}
