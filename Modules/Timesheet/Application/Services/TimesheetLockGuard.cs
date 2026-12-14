using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Modules.Timesheet.Application.Services
{
    public interface ITimesheetLockGuard
    {
        /// <summary>Throws <see cref="TimesheetLockedException"/> when the caller may not change timesheets dated in any of these months.</summary>
        Task EnsureCanEditAsync(IEnumerable<DateTime> dates, CancellationToken cancellationToken = default);
    }

    public sealed class TimesheetLockGuard : ITimesheetLockGuard
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public TimesheetLockGuard(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task EnsureCanEditAsync(IEnumerable<DateTime> dates, CancellationToken cancellationToken = default)
        {
            var user = await _currentUser.GetAsync(cancellationToken);
            if (user.IsPrivileged) return;

            var now = DateTime.UtcNow;
            foreach (var month in dates.Select(d => (d.Year, d.Month)).Distinct())
            {
                var period = await _unitOfWork.TimesheetPeriods.GetAll()
                    .FirstOrDefaultAsync(p => p.Year == month.Year && p.Month == month.Month, cancellationToken);
                var locked = period?.IsLocked(now) == true;
                if (!locked) continue;

                var status = user.UserId is Guid teacherId
                    ? (await _unitOfWork.TimesheetSubmissions.GetAll()
                        .FirstOrDefaultAsync(s => s.TeacherId == teacherId && s.Year == month.Year && s.Month == month.Month, cancellationToken))?.Status
                    : null;

                if (!TimesheetLockRules.CanEdit(user.IsPrivileged, locked, status))
                {
                    throw new TimesheetLockedException(
                        $"Timesheet tháng {month.Month}/{month.Year} đã bị khóa, bạn không thể chỉnh sửa. Hãy liên hệ admin nếu cần thay đổi.");
                }
            }
        }
    }
}
