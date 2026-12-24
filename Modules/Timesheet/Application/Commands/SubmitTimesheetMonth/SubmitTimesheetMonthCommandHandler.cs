using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Modules.Approval.Contracts;
using Modules.Timesheet.Application.Messages;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;
using Modules.Timesheet.Authorization;

namespace Modules.Timesheet.Application.Commands.SubmitTimesheetMonth
{
    public class SubmitTimesheetMonthCommandHandler : IRequestHandler<SubmitTimesheetMonthCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly INotificationService _notifications;
        private readonly TimesheetAuditLog _log;
        private readonly IApprovalRequests? _approvals;
        private readonly TimesheetApprovalUnits? _units;
        private readonly TimesheetMonthApprovalAdapter? _adapter;

        /// <remarks>The last three arguments are the approval flow; without them (or with the flow off) the legacy path runs unchanged.</remarks>
        public SubmitTimesheetMonthCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IUserDirectory directory, INotificationService notifications,
            TimesheetAuditLog log, IApprovalRequests? approvals = null, TimesheetApprovalUnits? units = null, TimesheetMonthApprovalAdapter? adapter = null)
        {
            _log = log;
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _directory = directory;
            _notifications = notifications;
            _approvals = approvals;
            _units = units;
            _adapter = adapter;
        }

        public async Task<bool> Handle(SubmitTimesheetMonthCommand request, CancellationToken cancellationToken)
        {
            var (year, month) = (request.Year, request.Month);
            var user = await _currentUser.GetAsync(cancellationToken);
            if (user.UserId is not Guid teacherId)
            {
                throw new ArgumentException(TimesheetMessages.TeacherAccountUnknown);
            }

            var period = await TimesheetClosing.FindPeriodAsync(_unitOfWork, year, month, cancellationToken);
            var submission = await TimesheetClosing.FindSubmissionAsync(_unitOfWork, teacherId, year, month, cancellationToken);
            if (!TimesheetLockRules.CanSubmit(period?.LockAt != null, submission?.Status))
            {
                throw new ArgumentException(string.Format(
                    submission != null && submission.Status != TimesheetSubmissionStatus.Reopened
                        ? TimesheetMessages.MonthAlreadySubmitted : TimesheetMessages.ClosingDateNotSet, month, year));
            }

            // Approval flow: Off (the default) is the legacy path; Shadow also records what the flow would do; Enforce starts a request.
            var mode = ApprovalMode.Off;
            IReadOnlyList<ApprovalUnitRef> involved = Array.Empty<ApprovalUnitRef>();
            if (_approvals != null && _units != null && _adapter != null)
            {
                involved = await _units.ResolveAsync(teacherId, year, month, null, cancellationToken);
                mode = await _approvals.GetModeAsync(TimesheetMonthApprovalProcess.Type, involved.Select(u => u.OrgUnitId).ToList(), year, month, cancellationToken);
            }
            if (mode == ApprovalMode.Enforce)
            {
                // Refuses (409) when no flow is published; nothing of the submit is staged then.
                await _approvals!.StartAsync(new ApprovalSubmitContext(TimesheetMonthApprovalProcess.Type, teacherId, teacherId, year, month), "ts:" + Guid.NewGuid().ToString("N"), cancellationToken);
            }

            var statusBefore = await TimesheetClosing.StageSubmittedAsync(_unitOfWork, teacherId, year, month, submission, user.Username, cancellationToken);

            var me = await _directory.FindByIdAsync(user.TenantId, teacherId, cancellationToken);
            var name = me?.DisplayName ?? user.Username;
            await _log.SubmissionAsync(teacherId, name, year, month, statusBefore, TimesheetSubmissionStatus.Submitted, cancellationToken);
            if (mode != ApprovalMode.Enforce)
            {
                // Those who can finalize the month are told it was submitted (ADMIN holds that permission too). In the flow the
                // approvers are told by the engine instead.
                var admins = await _directory.GetByPermissionAsync(user.TenantId, TimesheetAuthorizationCatalog.Finalize, includeAdministrators: true, cancellationToken);
                await _notifications.NotifyAsync(admins, new NotificationMessage(
                    "TIMESHEET_SUBMITTED",
                    string.Format(TimesheetMessages.NoticeSubmittedTitle, name, month, year),
                    string.Format(TimesheetMessages.NoticeSubmittedBody, name, month, year),
                    year, month, teacherId), cancellationToken);
            }
            if (mode == ApprovalMode.Shadow)
            {
                // Evidence only: no instance, task, notice or audit line, and it never throws for a resolution problem.
                var subject = await _adapter!.BuildSubjectAsync(teacherId, year, month, involved, cancellationToken);
                await _approvals!.RecordShadowAsync(TimesheetMonthApprovalProcess.Type, subject, teacherId, cancellationToken);
            }

            // The month's new state and its notifications are saved together.
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
