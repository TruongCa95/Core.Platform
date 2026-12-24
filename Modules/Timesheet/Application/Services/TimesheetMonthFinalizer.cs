using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Domain.Repositories;
using Modules.Payroll.Contracts;
using Modules.Timesheet.Application.Messages;

namespace Modules.Timesheet.Application.Services
{
    /// <summary>
    /// "Chốt công" of a teacher's month: the one domain operation behind both the legacy Finalize command and a fully
    /// approved month request (Approval Management V1, D10). It has no endpoint and no MediatR request
    /// reach it, only <c>FinalizeTimesheetMonthCommandHandler</c> (after its permission check) and
    /// <c>TimesheetMonthApprovalAdapter.HandleApprovedAsync</c> (after the engine proved every level approved). It only stages;
    /// the caller's single <c>CompleteAsync</c> saves it.
    /// </summary>
    public sealed class TimesheetMonthFinalizer
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserDirectory _directory;
        private readonly INotificationService _notifications;
        private readonly TimesheetAuditLog _log;

        public TimesheetMonthFinalizer(IUnitOfWork unitOfWork, IUserDirectory directory, INotificationService notifications, TimesheetAuditLog log)
        {
            _unitOfWork = unitOfWork;
            _directory = directory;
            _notifications = notifications;
            _log = log;
        }

        /// <param name="resolvedBy">Who is recorded as having resolved the month (the finalizing admin, or the last approver).</param>
        /// <param name="reason">Shown on the audit line; null for a direct finalize.</param>
        public async Task FinalizeAsync(string tenantId, string resolvedBy, Guid teacherId, int year, int month, string? reason, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var submission = await TimesheetClosing.FindSubmissionAsync(_unitOfWork, teacherId, year, month, cancellationToken);
            var statusBefore = submission?.Status;
            if (submission == null)
            {
                await _unitOfWork.TimesheetSubmissions.AddAsync(new TimesheetSubmission
                {
                    TeacherId = teacherId, Year = year, Month = month,
                    Status = TimesheetSubmissionStatus.Finalized, FinalizedAt = now, ResolvedBy = resolvedBy,
                    CreatedBy = resolvedBy, UpdatedBy = resolvedBy,
                });
            }
            else
            {
                submission.Status = TimesheetSubmissionStatus.Finalized;
                submission.FinalizedAt = now;
                submission.ResolvedBy = resolvedBy;
                submission.UpdatedBy = resolvedBy;
                submission.UpdatedDate = now;
                await _unitOfWork.TimesheetSubmissions.UpdateAsync(submission);
            }

            await TimesheetClosing.NotifyTeacherAsync(_directory, _notifications, tenantId, teacherId, "TIMESHEET_FINALIZED",
                string.Format(TimesheetMessages.NoticeFinalizedTitle, month, year),
                string.Format(TimesheetMessages.NoticeFinalizedBody, month, year), year, month, cancellationToken);

            // Next step: whoever approves payroll payments reviews this month in the payroll report.
            var teacher = await _directory.FindByIdAsync(tenantId, teacherId, cancellationToken);
            var name = teacher?.DisplayName ?? TimesheetMessages.AuditUnknownTeacher;
            await _log.SubmissionAsync(teacherId, teacher?.DisplayName, year, month, statusBefore, TimesheetSubmissionStatus.Finalized, cancellationToken, reason);
            var approvers = await _directory.GetByPermissionAsync(tenantId, PayrollPermissions.PaymentApprove, includeAdministrators: true, cancellationToken);
            await _notifications.NotifyAsync(approvers, new NotificationMessage(
                "PAYROLL_READY",
                string.Format(TimesheetMessages.NoticePayrollReadyTitle, name, month, year),
                string.Format(TimesheetMessages.NoticePayrollReadyBody, name, month, year),
                year, month, teacherId), cancellationToken);
        }
    }
}
