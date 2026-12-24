using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Modules.Approval.Contracts;
using Modules.Payroll.Contracts;
using Microsoft.EntityFrameworkCore;
using Modules.Timesheet.Application.Messages;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;
using Modules.Timesheet.Authorization;

namespace Modules.Timesheet.Application.Commands.ReopenTimesheetMonth
{
    public class ReopenTimesheetMonthCommandHandler : IRequestHandler<ReopenTimesheetMonthCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly INotificationService _notifications;
        private readonly IPermissionService _permissions;
        private readonly IPayrollPaymentQueries _payments;
        private readonly TimesheetAuditLog _log;
        private readonly IApprovalRequests? _approvals;

        public ReopenTimesheetMonthCommandHandler(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IUserDirectory directory, INotificationService notifications, IPermissionService permissions,
            IPayrollPaymentQueries payments, TimesheetAuditLog log, IApprovalRequests? approvals = null)
        {
            _log = log;
            _approvals = approvals;
            _payments = payments;
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _directory = directory;
            _notifications = notifications;
            _permissions = permissions;
        }

        public async Task<bool> Handle(ReopenTimesheetMonthCommand request, CancellationToken cancellationToken)
        {
            var (teacherId, year, month) = (request.TeacherId, request.Year, request.Month);
            await _permissions.EnsureAsync(TimesheetAuthorizationCatalog.Reopen, TimesheetClosing.AdminOnly, cancellationToken);
            var user = await _currentUser.GetAsync(cancellationToken);

            // Approved pay is frozen: reopening would let the timesheets drift away from what is (being) paid.
            var payment = await _payments.GetStatusAsync(teacherId, year, month, cancellationToken);
            if (payment != null)
            {
                throw new ArgumentException(string.Format(
                    payment == PayrollPaymentStatus.Paid ? TimesheetMessages.ReopenBlockedPaid : TimesheetMessages.ReopenBlockedApproved, month, year));
            }
            var now = DateTime.UtcNow;

            // A month in the approval flow goes back to the teacher: its active request ends (no callback), and an approved one is invalidated.
            if (_approvals != null)
            {
                var key = TimesheetMonthApprovalProcess.BusinessKey(teacherId, year, month);
                await _approvals.CancelActiveAsync(TimesheetMonthApprovalProcess.Type, key, TimesheetMessages.ApprovalReopenReason, cancellationToken);
                await _approvals.InvalidateApprovedAsync(TimesheetMonthApprovalProcess.Type, key, TimesheetMessages.ApprovalReopenReason, cancellationToken);
            }

            var submission = await TimesheetClosing.FindSubmissionAsync(_unitOfWork, teacherId, year, month, cancellationToken);
            var statusBefore = submission?.Status;
            if (submission == null)
            {
                await _unitOfWork.TimesheetSubmissions.AddAsync(new TimesheetSubmission
                {
                    TeacherId = teacherId, Year = year, Month = month,
                    Status = TimesheetSubmissionStatus.Reopened, ResolvedBy = user.Username,
                    CreatedBy = user.Username, UpdatedBy = user.Username,
                });
            }
            else
            {
                submission.Status = TimesheetSubmissionStatus.Reopened;
                submission.FinalizedAt = null;
                submission.ResolvedBy = user.Username;
                submission.UpdatedBy = user.Username;
                submission.UpdatedDate = now;
                await _unitOfWork.TimesheetSubmissions.UpdateAsync(submission);
            }

            var teacher = await TimesheetClosing.NotifyTeacherAsync(_directory, _notifications, user.TenantId, teacherId, "TIMESHEET_REOPENED",
                string.Format(TimesheetMessages.NoticeReopenedTitle, month, year),
                string.Format(TimesheetMessages.NoticeReopenedBody, month, year), year, month, cancellationToken);
            await _log.SubmissionAsync(teacherId, teacher?.DisplayName, year, month, statusBefore, TimesheetSubmissionStatus.Reopened, cancellationToken);

            // The month's new state and its notifications are saved together.
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
