using BuildingBlocks.Identity;
using Domain.Repositories;
using MediatR;

namespace Modules.Notification.Application.Commands.MarkNotificationRead
{
    public class MarkNotificationReadCommandHandler : IRequestHandler<MarkNotificationReadCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public MarkNotificationReadCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(MarkNotificationReadCommand request, CancellationToken cancellationToken)
        {
            var user = await _currentUser.GetAsync(cancellationToken);
            if (user.UserId is not Guid userId) return false;

            // GetOne is tracked, so the change below is saved.
            var row = await _unitOfWork.Notifications.GetOne(x => x.Id == request.Id && x.RecipientUserId == userId);
            if (row == null) return false;
            if (!row.IsRead)
            {
                row.IsRead = true;
                await _unitOfWork.Notifications.UpdateAsync(row);
                await _unitOfWork.CompleteAsync();
            }
            return true;
        }
    }
}
