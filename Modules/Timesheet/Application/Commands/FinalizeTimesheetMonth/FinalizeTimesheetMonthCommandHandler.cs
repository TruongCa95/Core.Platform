using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Modules.Payroll.Contracts;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;
using Modules.Timesheet.Authorization;

namespace Modules.Timesheet.Application.Commands.FinalizeTimesheetMonth
{
    public class FinalizeTimesheetMonthCommandHandler : IRequestHandler<FinalizeTimesheetMonthCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly INotificationService _notifications;
        private readonly IPermissionService _permissions;

        public FinalizeTimesheetMonthCommandHandler(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IUserDirectory directory, INotificationService notifications, IPermissionService permissions)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _directory = directory;
            _notifications = notifications;
            _permissions = permissions;
        }

        public async Task<bool> Handle(FinalizeTimesheetMonthCommand request, CancellationToken cancellationToken)
        {
            var (teacherId, year, month) = (request.TeacherId, request.Year, request.Month);
            await _permissions.EnsureAsync(TimesheetAuthorizationCatalog.Finalize, TimesheetClosing.AdminOnly, cancellationToken);
            var user = await _currentUser.GetAsync(cancellationToken);
            var now = DateTime.UtcNow;

            var submission = await TimesheetClosing.FindSubmissionAsync(_unitOfWork, teacherId, year, month, cancellationToken);
            if (submission == null)
            {
                await _unitOfWork.TimesheetSubmissions.AddAsync(new TimesheetSubmission
                {
                    TeacherId = teacherId, Year = year, Month = month,
                    Status = TimesheetSubmissionStatus.Finalized, FinalizedAt = now, ResolvedBy = user.Username,
                    CreatedBy = user.Username, UpdatedBy = user.Username,
                });
            }
            else
            {
                submission.Status = TimesheetSubmissionStatus.Finalized;
                submission.FinalizedAt = now;
                submission.ResolvedBy = user.Username;
                submission.UpdatedBy = user.Username;
                submission.UpdatedDate = now;
                await _unitOfWork.TimesheetSubmissions.UpdateAsync(submission);
            }

            await TimesheetClosing.NotifyTeacherAsync(_directory, _notifications, user.TenantId, teacherId, "TIMESHEET_FINALIZED",
                $"Đã chốt công tháng {month}/{year}",
                $"Admin đã chốt công timesheet tháng {month}/{year} của bạn.", year, month, cancellationToken);

            // Next step: whoever approves payroll payments reviews this month in the payroll report.
            var teacher = await _directory.FindByIdAsync(user.TenantId, teacherId, cancellationToken);
            var name = teacher?.DisplayName ?? "giáo viên";
            var approvers = await _directory.GetByPermissionAsync(user.TenantId, PayrollPermissions.PaymentApprove, includeAdministrators: true, cancellationToken);
            await _notifications.NotifyAsync(approvers, new NotificationMessage(
                "PAYROLL_READY",
                $"Lương tháng {month}/{year} của {name} chờ duyệt",
                $"Đã chốt công tháng {month}/{year} của {name}. Vui lòng xem lại trong Báo cáo lương và bấm Approve để chuyển thanh toán.",
                year, month, teacherId), cancellationToken);

            // The month's new state and its notifications are saved together.
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
