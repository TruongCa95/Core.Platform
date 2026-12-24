using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using BuildingBlocks.Notifications;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Classroom.Contracts;
using Modules.Payroll.Application.Messages;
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
        private readonly PayrollAuditLog _log;

        public RejectKpiChangeCommandHandler(
            IUnitOfWork unitOfWork, IClassroomQueries classrooms, ICurrentUserService currentUser,
            IUserDirectory directory, INotificationService notifications, IClassUnitScope unitScope, PayrollAuditLog log)
        {
            _log = log;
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
                         ?? throw new KeyNotFoundException(PayrollMessages.KpiRequestNotFound);
            if (change.Status != KpiChangeRequestStatus.Pending)
            {
                throw new ArgumentException(PayrollMessages.KpiRequestHandled);
            }

            await _unitScope.EnsureInScopeAsync(request.Scope, new[] { change.ClassroomId }, cancellationToken);

            var user = await _currentUser.GetAsync(cancellationToken);
            if (change.RequestedById != null && change.RequestedById == user.UserId)
            {
                throw new OperationNotAllowedException(PayrollMessages.KpiCannotHandleOwn);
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

            var classroom = await _classrooms.FindAsync(change.ClassroomId, cancellationToken);
            var classCode = classroom?.ClassCode ?? string.Empty;
            await _log.KpiAsync(PayrollAuditActions.KpiRejected, classCode, change.Year, change.Month, classroom?.OrgUnitId,
                change.CurrentKPI, change.RequestedKPI, change.ReviewNote, cancellationToken);

            if (change.RequestedById is Guid requesterId)
            {
                var requester = await _directory.FindByIdAsync(user.TenantId, requesterId, cancellationToken);
                if (requester != null)
                {
                    await _notifications.NotifyAsync(new[] { requester }, new NotificationMessage(
                        "KPI_CHANGE_REJECTED",
                        string.Format(PayrollMessages.NoticeKpiRejectedTitle, classCode, change.Month, change.Year),
                        string.Format(PayrollMessages.NoticeKpiRejectedBody, user.Username, classCode, change.Month, change.Year, KpiLabels.Of(change.RequestedKPI), change.ReviewNote),
                        change.Year, change.Month), cancellationToken);
                }
            }

            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
