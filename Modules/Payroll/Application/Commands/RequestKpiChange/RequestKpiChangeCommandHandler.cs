using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Domain.Entities.Payroll;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Classroom.Contracts;
using Modules.Payroll.Application.Messages;
using Modules.Payroll.Application.Services;
using Modules.Payroll.Authorization;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Commands.RequestKpiChange
{
    public class RequestKpiChangeCommandHandler : IRequestHandler<RequestKpiChangeCommand, Guid>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClassroomQueries _classrooms;
        private readonly IClassUnitScope _unitScope;
        private readonly IPayrollTimesheetSource _timesheets;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly INotificationService _notifications;
        private readonly PayrollAuditLog _log;

        public RequestKpiChangeCommandHandler(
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

        public async Task<Guid> Handle(RequestKpiChangeCommand request, CancellationToken cancellationToken)
        {
            await _unitScope.EnsureInScopeAsync(request.Scope, new[] { request.ClassroomId }, cancellationToken);
            var classroom = await KpiChangeRules.EnsureCanChangeAsync(
                request.ClassroomId, request.Year, request.Month, _classrooms, _timesheets, _unitOfWork, cancellationToken);

            var current = await _unitOfWork.TeacherClassMonthlyKPIs.GetAll()
                .FirstOrDefaultAsync(k => k.IsActive && k.ClassroomId == request.ClassroomId && k.Year == request.Year && k.Month == request.Month, cancellationToken);
            var note = request.Note?.Trim() ?? string.Empty;
            if (current != null && current.KPI == request.KPI && current.Note == note)
            {
                throw new ArgumentException(PayrollMessages.KpiNoChange);
            }

            var user = await _currentUser.GetAsync(cancellationToken);
            var now = DateTime.UtcNow;

            // One open request per class and month: a new one replaces the one still waiting.
            var pending = await _unitOfWork.KpiChangeRequests
                .GetListByCondition(r => r.IsActive && r.ClassroomId == request.ClassroomId && r.Year == request.Year && r.Month == request.Month
                                         && r.Status == KpiChangeRequestStatus.Pending)
                .ToListAsync(cancellationToken);
            foreach (var old in pending)
            {
                old.Status = KpiChangeRequestStatus.Superseded;
                old.UpdatedBy = user.Username;
                old.UpdatedDate = now;
                await _unitOfWork.KpiChangeRequests.UpdateAsync(old);
            }

            var change = new KpiChangeRequest
            {
                ClassroomId = request.ClassroomId,
                Year = request.Year,
                Month = request.Month,
                CurrentKPI = current?.KPI,
                RequestedKPI = request.KPI,
                // The KPI's own reason ("lý do đạt KPI") is the reason for the change: one text, kept in both.
                Note = note,
                Reason = note,
                Status = KpiChangeRequestStatus.Pending,
                RequestedById = user.UserId,
                RequestedBy = user.Username,
                RequestedAt = now,
                CreatedBy = user.Username,
                UpdatedBy = user.Username,
                CreatedDate = now,
                UpdatedDate = now,
            };
            await _unitOfWork.KpiChangeRequests.AddAsync(change);

            // The approvers are told; the requester is not asked to approve their own change.
            var approvers = (await _directory.GetByPermissionAsync(user.TenantId, PayrollAuthorizationCatalog.KpiApprove, includeAdministrators: true, classroom.OrgUnitId, cancellationToken))
                .Where(a => a.Id != user.UserId);
            var from = current?.KPI is KiEnums k ? KpiLabels.Of(k) : string.Format(PayrollMessages.KpiDefaultSuffix, KpiLabels.Of(KiEnums.B));
            await _notifications.NotifyAsync(approvers, new NotificationMessage(
                "KPI_CHANGE_REQUESTED",
                string.Format(PayrollMessages.NoticeKpiRequestedTitle, classroom.ClassCode, request.Month, request.Year),
                string.Format(PayrollMessages.NoticeKpiRequestedBody, user.Username, classroom.ClassCode, request.Month, request.Year, from, KpiLabels.Of(request.KPI), change.Reason),
                request.Year, request.Month), cancellationToken);

            await _log.KpiAsync(PayrollAuditActions.KpiRequested, classroom.ClassCode, request.Year, request.Month, classroom.OrgUnitId,
                current?.KPI, request.KPI, change.Reason, cancellationToken);
            await _unitOfWork.CompleteAsync();
            return change.Id;
        }
    }
}
