using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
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

        public SubmitTimesheetMonthCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IUserDirectory directory, INotificationService notifications)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _directory = directory;
            _notifications = notifications;
        }

        public async Task<bool> Handle(SubmitTimesheetMonthCommand request, CancellationToken cancellationToken)
        {
            var (year, month) = (request.Year, request.Month);
            var user = await _currentUser.GetAsync(cancellationToken);
            if (user.UserId is not Guid teacherId)
            {
                throw new ArgumentException("Không xác định được tài khoản giáo viên.");
            }

            var period = await TimesheetClosing.FindPeriodAsync(_unitOfWork, year, month, cancellationToken);
            var submission = await TimesheetClosing.FindSubmissionAsync(_unitOfWork, teacherId, year, month, cancellationToken);
            if (!TimesheetLockRules.CanSubmit(period?.LockAt != null, submission?.Status))
            {
                throw new ArgumentException(submission != null && submission.Status != TimesheetSubmissionStatus.Reopened
                    ? $"Timesheet tháng {month}/{year} đã được gửi, không thể gửi lại."
                    : $"Admin chưa đặt ngày chốt công tháng {month}/{year} nên chưa thể submit.");
            }

            var now = DateTime.UtcNow;
            if (submission == null)
            {
                await _unitOfWork.TimesheetSubmissions.AddAsync(new TimesheetSubmission
                {
                    TeacherId = teacherId, Year = year, Month = month,
                    Status = TimesheetSubmissionStatus.Submitted, SubmittedAt = now,
                    CreatedBy = user.Username, UpdatedBy = user.Username,
                });
            }
            else
            {
                submission.Status = TimesheetSubmissionStatus.Submitted;
                submission.SubmittedAt = now;
                submission.FinalizedAt = null;
                submission.UpdatedBy = user.Username;
                submission.UpdatedDate = now;
                await _unitOfWork.TimesheetSubmissions.UpdateAsync(submission);
            }

            var me = await _directory.FindByIdAsync(user.TenantId, teacherId, cancellationToken);
            var name = me?.DisplayName ?? user.Username;
            // Those who can finalize the month are told it was submitted (ADMIN holds that permission too).
            var admins = await _directory.GetByPermissionAsync(user.TenantId, TimesheetAuthorizationCatalog.Finalize, includeAdministrators: true, cancellationToken);
            await _notifications.NotifyAsync(admins, new NotificationMessage(
                "TIMESHEET_SUBMITTED",
                $"{name} đã submit timesheet tháng {month}/{year}",
                $"{name} đã rà soát và gửi timesheet tháng {month}/{year}. Vui lòng kiểm tra và chốt công.",
                year, month, teacherId), cancellationToken);

            // The month's new state and its notifications are saved together.
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
