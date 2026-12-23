using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using BuildingBlocks.Notifications;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Classroom.Contracts;
using Modules.Payroll.Application.Services;

namespace Modules.Payroll.Application.Commands.RejectKpiChange
{
    public class RejectKpiChangeCommandHandler : IRequestHandler<RejectKpiChangeCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClassroomQueries _classrooms;
        private readonly IClassUnitScope _unitScope;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly INotificationService _notifications;

        public RejectKpiChangeCommandHandler(
            IUnitOfWork unitOfWork, IClassroomQueries classrooms, ICurrentUserService currentUser,
            IUserDirectory directory, INotificationService notifications, IClassUnitScope unitScope)
        {
            _unitScope = unitScope;
            _unitOfWork = unitOfWork;
            _classrooms = classrooms;
            _currentUser = currentUser;
            _directory = directory;
            _notifications = notifications;
        }

        public async Task<bool> Handle(RejectKpiChangeCommand request, CancellationToken cancellationToken)
        {
            var change = await _unitOfWork.KpiChangeRequests
                             .GetListByCondition(r => r.IsActive && r.Id == request.Id).FirstOrDefaultAsync(cancellationToken)
                         ?? throw new KeyNotFoundException("Không tìm thấy yêu cầu thay đổi KPI.");
            if (change.Status != KpiChangeRequestStatus.Pending)
            {
                throw new ArgumentException("Yêu cầu này đã được xử lý hoặc đã được thay bằng yêu cầu mới hơn.");
            }

            await _unitScope.EnsureInScopeAsync(request.Scope, new[] { change.ClassroomId }, cancellationToken);

            await _unitScope.EnsureInScopeAsync(request.Scope, new[] { change.ClassroomId }, cancellationToken);

            var user = await _currentUser.GetAsync(cancellationToken);
            if (change.RequestedById != null && change.RequestedById == user.UserId)
            {
                throw new OperationNotAllowedException("Bạn không thể tự xử lý yêu cầu thay đổi KPI của chính mình.");
            }

            var now = DateTime.UtcNow;
            change.Status = KpiChangeRequestStatus.Rejected;
            change.ReviewedById = user.UserId;
            change.ReviewedBy = user.Username;
            change.ReviewedAt = now;
            change.ReviewNote = request.Note.Trim();
            change.UpdatedBy = user.Username;
            change.UpdatedDate = now;
            await _unitOfWork.KpiChangeRequests.UpdateAsync(change);

            if (change.RequestedById is Guid requesterId)
            {
                var requester = await _directory.FindByIdAsync(user.TenantId, requesterId, cancellationToken);
                var classCode = (await _classrooms.FindAsync(change.ClassroomId, cancellationToken))?.ClassCode ?? string.Empty;
                if (requester != null)
                {
                    await _notifications.NotifyAsync(new[] { requester }, new NotificationMessage(
                        "KPI_CHANGE_REJECTED",
                        $"Yêu cầu đổi KPI lớp {classCode} tháng {change.Month}/{change.Year} bị từ chối",
                        $"{user.Username} đã từ chối đổi KPI lớp {classCode} tháng {change.Month}/{change.Year} sang {KpiLabels.Of(change.RequestedKPI)}. Lý do: {change.ReviewNote}",
                        change.Year, change.Month), cancellationToken);
                }
            }

            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
