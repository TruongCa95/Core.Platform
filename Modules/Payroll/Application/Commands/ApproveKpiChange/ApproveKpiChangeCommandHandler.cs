using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using BuildingBlocks.Notifications;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Classroom.Contracts;
using Modules.Payroll.Application.Messages;
using Modules.Payroll.Application.Services;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Commands.ApproveKpiChange
{
    public class ApproveKpiChangeCommandHandler : IRequestHandler<ApproveKpiChangeCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClassroomQueries _classrooms;
        private readonly IClassUnitScope _unitScope;
        private readonly IPayrollTimesheetSource _timesheets;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly INotificationService _notifications;
        private readonly PayrollAuditLog _log;

        public ApproveKpiChangeCommandHandler(
            IUnitOfWork unitOfWork, IClassroomQueries classrooms, IPayrollTimesheetSource timesheets,
            ICurrentUserService currentUser, IUserDirectory directory, INotificationService notifications,
            IClassUnitScope unitScope, PayrollAuditLog log)
        {
            _log = log;
            _unitScope = unitScope;
            _unitOfWork = unitOfWork;
            _classrooms = classrooms;
            _timesheets = timesheets;
            _currentUser = currentUser;
            _directory = directory;
            _notifications = notifications;
        }

        public async Task<bool> Handle(ApproveKpiChangeCommand request, CancellationToken cancellationToken)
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
            // The point of the approval is a second pair of eyes.
            if (change.RequestedById != null && change.RequestedById == user.UserId)
            {
                throw new OperationNotAllowedException(PayrollMessages.KpiCannotApproveOwn);
            }

            var classroom = await KpiChangeRules.EnsureCanChangeAsync(
                change.ClassroomId, change.Year, change.Month, _classrooms, _timesheets, _unitOfWork, cancellationToken);

            var now = DateTime.UtcNow;
            var kpi = await _unitOfWork.TeacherClassMonthlyKPIs
                .GetListByCondition(k => k.ClassroomId == change.ClassroomId && k.Year == change.Year && k.Month == change.Month)
                .FirstOrDefaultAsync(cancellationToken);
            var kpiBefore = kpi is { IsActive: true } ? kpi.KPI : (KiEnums?)null;
            if (kpi != null)
            {
                kpi.KPI = change.RequestedKPI;
                kpi.Note = change.Note;
                kpi.IsActive = true;
                kpi.UpdatedBy = user.Username;
                kpi.UpdatedDate = now;
                await _unitOfWork.TeacherClassMonthlyKPIs.UpdateAsync(kpi);
            }
            else
            {
                await _unitOfWork.TeacherClassMonthlyKPIs.AddAsync(new TeacherClassMonthlyKPI
                {
                    ClassroomId = change.ClassroomId,
                    Year = change.Year,
                    Month = change.Month,
                    KPI = change.RequestedKPI,
                    Note = change.Note,
                    CreatedBy = user.Username,
                    UpdatedBy = user.Username,
                    CreatedDate = now,
                    UpdatedDate = now,
                });
            }

            change.Status = KpiChangeRequestStatus.Approved;
            change.ReviewedById = user.UserId;
            change.ReviewedBy = user.Username;
            change.ReviewedAt = now;
            change.ReviewNote = request.Note?.Trim() ?? string.Empty;
            change.UpdatedBy = user.Username;
            change.UpdatedDate = now;
            await _unitOfWork.KpiChangeRequests.UpdateAsync(change);

            await NotifyRequesterAsync(user, change.RequestedById, new NotificationMessage(
                "KPI_CHANGE_APPROVED",
                string.Format(PayrollMessages.NoticeKpiApprovedTitle, classroom.ClassCode, change.Month, change.Year),
                string.Format(PayrollMessages.NoticeKpiApprovedBody, user.Username, classroom.ClassCode, change.Month, change.Year, KpiLabels.Of(change.RequestedKPI))
                    + (string.IsNullOrEmpty(change.ReviewNote) ? string.Empty : string.Format(PayrollMessages.NoticeKpiApprovedNote, change.ReviewNote)),
                change.Year, change.Month), cancellationToken);

            await _log.KpiAsync(PayrollAuditActions.KpiApproved, classroom.ClassCode, change.Year, change.Month, classroom.OrgUnitId,
                kpiBefore, change.RequestedKPI, change.ReviewNote, cancellationToken);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        private async Task NotifyRequesterAsync(CurrentUser user, Guid? requesterId, NotificationMessage message, CancellationToken cancellationToken)
        {
            if (requesterId is not Guid id) return;
            var requester = await _directory.FindByIdAsync(user.TenantId, id, cancellationToken);
            if (requester != null) await _notifications.NotifyAsync(new[] { requester }, message, cancellationToken);
        }
    }
}
