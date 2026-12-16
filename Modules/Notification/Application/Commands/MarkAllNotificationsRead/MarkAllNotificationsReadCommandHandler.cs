using BuildingBlocks.Identity;
using Domain.Repositories;
using MediatR;

namespace Modules.Notification.Application.Commands.MarkAllNotificationsRead
{
    public class MarkAllNotificationsReadCommandHandler : IRequestHandler<MarkAllNotificationsReadCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public MarkAllNotificationsReadCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(MarkAllNotificationsReadCommand request, CancellationToken cancellationToken)
        {
            var user = await _currentUser.GetAsync(cancellationToken);
            if (user.UserId is not Guid userId) return 0;

            var unread = await _unitOfWork.Notifications.GetListByConditionAsync(x => x.RecipientUserId == userId && !x.IsRead);
            foreach (var row in unread) row.IsRead = true;
            if (unread.Count > 0)
            {
                await _unitOfWork.Notifications.UpdateByIdsAsync(unread);
                await _unitOfWork.CompleteAsync();
            }
            return unread.Count;
        }
    }
}
