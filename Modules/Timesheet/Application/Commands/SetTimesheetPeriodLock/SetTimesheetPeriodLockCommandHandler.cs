using BuildingBlocks.Helpers;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Domain.Entities.TimeSheet;
using Domain.Repositories;
using MediatR;
using Modules.Timesheet.Application.Messages;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;
using Modules.Timesheet.Authorization;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Commands.SetTimesheetPeriodLock
{
    public class SetTimesheetPeriodLockCommandHandler : IRequestHandler<SetTimesheetPeriodLockCommand, MonthStatusDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly INotificationService _notifications;
        private readonly IPermissionService _permissions;
        private readonly TimesheetAuditLog _log;

        public SetTimesheetPeriodLockCommandHandler(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IUserDirectory directory, INotificationService notifications, IPermissionService permissions,
            TimesheetAuditLog log)
        {
            _log = log;
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _directory = directory;
            _notifications = notifications;
            _permissions = permissions;
        }

        public async Task<MonthStatusDto> Handle(SetTimesheetPeriodLockCommand request, CancellationToken cancellationToken)
        {
            await _permissions.EnsureAsync(TimesheetAuthorizationCatalog.PeriodLock, TimesheetClosing.AdminOnly, cancellationToken);
            var user = await _currentUser.GetAsync(cancellationToken);
            var (year, month) = (request.Year, request.Month);
            var lockAtUtc = request.LockAt?.UtcDateTime;

            var period = await TimesheetClosing.FindPeriodAsync(_unitOfWork, year, month, cancellationToken);
            var lockBefore = period?.LockAt;
            await _log.PeriodLockAsync(year, month, lockBefore.AsUtc(), lockAtUtc, cancellationToken);
            if (period == null)
            {
                period = new TimesheetPeriod { Year = year, Month = month, LockAt = lockAtUtc, CreatedBy = user.Username, UpdatedBy = user.Username };
                await _unitOfWork.TimesheetPeriods.AddAsync(period);
            }
            else
            {
                period.LockAt = lockAtUtc;
                period.UpdatedBy = user.Username;
                period.UpdatedDate = DateTime.UtcNow;
                await _unitOfWork.TimesheetPeriods.UpdateAsync(period);
            }

            if (request.Notify && lockAtUtc.HasValue)
            {
                var alreadyLocked = lockAtUtc.Value <= DateTime.UtcNow;
                var teachers = await _directory.GetByPermissionAsync(user.TenantId, TimesheetAuthorizationCatalog.Submit, includeAdministrators: false, cancellationToken);
                var when = VietnamTime.Format(lockAtUtc.Value);
                await _notifications.NotifyAsync(teachers, new NotificationMessage(
                    "TIMESHEET_LOCKED",
                    alreadyLocked ? string.Format(TimesheetMessages.NoticeLockedTitle, month, year) : string.Format(TimesheetMessages.NoticeLockDateTitle, month, year, when),
                    alreadyLocked ? string.Format(TimesheetMessages.NoticeLockedBody, month, year) : string.Format(TimesheetMessages.NoticeLockDateBody, month, year, when),
                    year, month), cancellationToken);
            }

            // Saved before the status is read back from the database.
            await _unitOfWork.CompleteAsync();
            return await TimesheetClosing.BuildStatusAsync(_unitOfWork, _currentUser, _permissions, year, month, cancellationToken);
        }
    }
}
