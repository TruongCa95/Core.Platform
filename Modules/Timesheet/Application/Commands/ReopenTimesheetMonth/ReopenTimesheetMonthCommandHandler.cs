using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Modules.Payroll.Contracts;
using Microsoft.EntityFrameworkCore;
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

        public ReopenTimesheetMonthCommandHandler(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IUserDirectory directory, INotificationService notifications, IPermissionService permissions,
            IPayrollPaymentQueries payments)
        {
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
                throw new ArgumentException(payment == PayrollPaymentStatus.Paid
                    ? $"Lương tháng {month}/{year} của giáo viên này đã được thanh toán nên không mở lại được."
                    : $"Lương tháng {month}/{year} của giáo viên này đã được duyệt. Hãy hủy duyệt trong Báo cáo lương trước khi mở lại.");
            }
            var now = DateTime.UtcNow;

            var submission = await TimesheetClosing.FindSubmissionAsync(_unitOfWork, teacherId, year, month, cancellationToken);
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

            await TimesheetClosing.NotifyTeacherAsync(_directory, _notifications, user.TenantId, teacherId, "TIMESHEET_REOPENED",
                $"Timesheet tháng {month}/{year} đã được mở lại",
                $"Admin đã mở lại timesheet tháng {month}/{year} để bạn chỉnh sửa. Sau khi sửa xong hãy bấm Submitted lại.", year, month, cancellationToken);

            // The month's new state and its notifications are saved together.
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
