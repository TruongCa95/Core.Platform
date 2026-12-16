using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Timesheet.Authorization;

namespace Modules.Timesheet.Application.Services
{
    public sealed class TimesheetLockGuard : ITimesheetLockGuard
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IPermissionService _permissions;

        public TimesheetLockGuard(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IPermissionService permissions)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _permissions = permissions;
        }

        public async Task EnsureCanEditAsync(IEnumerable<DateTime> dates, CancellationToken cancellationToken = default)
        {
            // Editing locked or submitted months is a permission of its own, never a role name.
            if (await _permissions.HasAsync(TimesheetAuthorizationCatalog.LockedEdit, cancellationToken)) return;
            var user = await _currentUser.GetAsync(cancellationToken);

            var now = DateTime.UtcNow;
            foreach (var month in dates.Select(d => (d.Year, d.Month)).Distinct())
            {
                var period = await _unitOfWork.TimesheetPeriods.GetAll()
                    .FirstOrDefaultAsync(p => p.Year == month.Year && p.Month == month.Month, cancellationToken);
                var locked = period?.IsLocked(now) == true;

                // A month the teacher already submitted is closed for them even before its closing date.
                var status = user.UserId is Guid teacherId
                    ? (await _unitOfWork.TimesheetSubmissions.GetAll()
                        .FirstOrDefaultAsync(s => s.TeacherId == teacherId && s.Year == month.Year && s.Month == month.Month, cancellationToken))?.Status
                    : null;

                if (!TimesheetLockRules.CanEdit(false, locked, status))
                {
                    throw new TimesheetLockedException(
                        locked
                            ? $"Timesheet tháng {month.Month}/{month.Year} đã bị khóa, bạn không thể chỉnh sửa. Hãy liên hệ admin nếu cần thay đổi."
                            : $"Bạn đã submit timesheet tháng {month.Month}/{month.Year} nên không chỉnh sửa được nữa. Hãy liên hệ admin để mở lại nếu cần thay đổi.");
                }
            }
        }
    }
}
