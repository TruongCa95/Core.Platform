using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using BuildingBlocks.Notifications;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Modules.Timesheet.Application.Services
{
    public sealed record MonthStatusDto(
        int Year, int Month, DateTime? LockAt, bool IsLocked, bool IsAdmin,
        string? MyStatus, bool CanEdit, bool CanSubmit);

    public sealed record SubmissionRowDto(
        Guid TeacherId, string TeacherName, string Email, string? Status,
        DateTime? SubmittedAt, DateTime? FinalizedAt, string ResolvedBy);

    public interface ITimesheetClosingService
    {
        Task<MonthStatusDto> GetStatusAsync(int year, int month, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<SubmissionRowDto>> GetSubmissionsAsync(int year, int month, CancellationToken cancellationToken = default);
        Task<MonthStatusDto> SetLockAsync(int year, int month, DateTime? lockAtUtc, bool notify, CancellationToken cancellationToken = default);
        Task SubmitAsync(int year, int month, CancellationToken cancellationToken = default);
        Task FinalizeAsync(Guid teacherId, int year, int month, CancellationToken cancellationToken = default);
        Task ReopenAsync(Guid teacherId, int year, int month, CancellationToken cancellationToken = default);
    }

    public sealed class TimesheetClosingService : ITimesheetClosingService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly INotificationService _notifications;

        public TimesheetClosingService(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IUserDirectory directory, INotificationService notifications)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _directory = directory;
            _notifications = notifications;
        }

        public async Task<MonthStatusDto> GetStatusAsync(int year, int month, CancellationToken cancellationToken = default)
        {
            ValidateMonth(year, month);
            var user = await _currentUser.GetAsync(cancellationToken);
            var period = await FindPeriodAsync(year, month, cancellationToken);
            var locked = period?.IsLocked(DateTime.UtcNow) == true;
            var status = user.UserId is Guid id ? (await FindSubmissionAsync(id, year, month, cancellationToken))?.Status : null;

            return new MonthStatusDto(
                year, month, VietnamTime.AsUtc(period?.LockAt), locked, user.IsPrivileged,
                status?.ToString(),
                TimesheetLockRules.CanEdit(user.IsPrivileged, locked, status),
                !user.IsPrivileged && TimesheetLockRules.CanSubmit(locked, status));
        }

        public async Task<IReadOnlyList<SubmissionRowDto>> GetSubmissionsAsync(int year, int month, CancellationToken cancellationToken = default)
        {
            ValidateMonth(year, month);
            var user = await RequireAdminAsync(cancellationToken);

            var teachers = await _directory.GetByRolesAsync(user.TenantId, AppRoles.Teaching, cancellationToken);
            var submissions = await _unitOfWork.TimesheetSubmissions.GetAll()
                .Where(s => s.Year == year && s.Month == month)
                .ToListAsync(cancellationToken);

            return teachers
                .OrderBy(t => t.DisplayName)
                .Select(t =>
                {
                    var s = submissions.FirstOrDefault(x => x.TeacherId == t.Id);
                    return new SubmissionRowDto(t.Id, t.DisplayName, t.Email, s?.Status.ToString(), VietnamTime.AsUtc(s?.SubmittedAt), VietnamTime.AsUtc(s?.FinalizedAt), s?.ResolvedBy ?? string.Empty);
                })
                .ToList();
        }

        public async Task<MonthStatusDto> SetLockAsync(int year, int month, DateTime? lockAtUtc, bool notify, CancellationToken cancellationToken = default)
        {
            ValidateMonth(year, month);
            var user = await RequireAdminAsync(cancellationToken);

            var period = await FindPeriodAsync(year, month, cancellationToken);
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

            if (notify && lockAtUtc.HasValue)
            {
                var alreadyLocked = lockAtUtc.Value <= DateTime.UtcNow;
                var teachers = await _directory.GetByRolesAsync(user.TenantId, AppRoles.Teaching, cancellationToken);
                var when = VietnamTime.Format(lockAtUtc.Value);
                await _notifications.NotifyAsync(teachers, new NotificationMessage(
                    "TIMESHEET_LOCKED",
                    alreadyLocked ? $"Timesheet tháng {month}/{year} đã khóa" : $"Timesheet tháng {month}/{year} sẽ khóa lúc {when}",
                    alreadyLocked
                        ? $"Admin đã khóa timesheet tháng {month}/{year}, bạn không thể chỉnh sửa nữa. Hãy xem lại các timesheet đã khai báo và bấm Submitted nếu mọi thứ đã đúng."
                        : $"Admin đặt khóa timesheet tháng {month}/{year} vào {when}. Sau thời điểm này bạn không thể chỉnh sửa; hãy hoàn tất khai báo, rồi xem lại và bấm Submitted.",
                    year, month), cancellationToken);
            }

            return await GetStatusAsync(year, month, cancellationToken);
        }

        public async Task SubmitAsync(int year, int month, CancellationToken cancellationToken = default)
        {
            ValidateMonth(year, month);
            var user = await _currentUser.GetAsync(cancellationToken);
            if (user.UserId is not Guid teacherId)
            {
                throw new ArgumentException("Không xác định được tài khoản giáo viên.");
            }

            var period = await FindPeriodAsync(year, month, cancellationToken);
            var submission = await FindSubmissionAsync(teacherId, year, month, cancellationToken);
            if (!TimesheetLockRules.CanSubmit(period?.IsLocked(DateTime.UtcNow) == true, submission?.Status))
            {
                throw new ArgumentException(submission != null && submission.Status != TimesheetSubmissionStatus.Reopened
                    ? $"Timesheet tháng {month}/{year} đã được gửi, không thể gửi lại."
                    : $"Timesheet tháng {month}/{year} chưa bị khóa nên chưa thể submit.");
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

            var me = await _directory.FindByIdAsync(teacherId, cancellationToken);
            var name = me?.DisplayName ?? user.Username;
            var admins = await _directory.GetByRolesAsync(user.TenantId, new[] { AppRoles.Admin }, cancellationToken);
            await _notifications.NotifyAsync(admins, new NotificationMessage(
                "TIMESHEET_SUBMITTED",
                $"{name} đã submit timesheet tháng {month}/{year}",
                $"{name} đã rà soát và gửi timesheet tháng {month}/{year}. Vui lòng kiểm tra và chốt công.",
                year, month, teacherId), cancellationToken);
        }

        public async Task FinalizeAsync(Guid teacherId, int year, int month, CancellationToken cancellationToken = default)
        {
            ValidateMonth(year, month);
            var user = await RequireAdminAsync(cancellationToken);
            var now = DateTime.UtcNow;

            var submission = await FindSubmissionAsync(teacherId, year, month, cancellationToken);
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

            await NotifyTeacherAsync(teacherId, "TIMESHEET_FINALIZED",
                $"Đã chốt công tháng {month}/{year}",
                $"Admin đã chốt công timesheet tháng {month}/{year} của bạn.", year, month, cancellationToken);
        }

        public async Task ReopenAsync(Guid teacherId, int year, int month, CancellationToken cancellationToken = default)
        {
            ValidateMonth(year, month);
            var user = await RequireAdminAsync(cancellationToken);
            var now = DateTime.UtcNow;

            var submission = await FindSubmissionAsync(teacherId, year, month, cancellationToken);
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

            await NotifyTeacherAsync(teacherId, "TIMESHEET_REOPENED",
                $"Timesheet tháng {month}/{year} đã được mở lại",
                $"Admin đã mở lại timesheet tháng {month}/{year} để bạn chỉnh sửa. Sau khi sửa xong hãy bấm Submitted lại.", year, month, cancellationToken);
        }

        private async Task NotifyTeacherAsync(Guid teacherId, string type, string title, string message, int year, int month, CancellationToken cancellationToken)
        {
            var teacher = await _directory.FindByIdAsync(teacherId, cancellationToken);
            if (teacher == null) return;
            await _notifications.NotifyAsync(new[] { teacher }, new NotificationMessage(type, title, message, year, month, teacherId), cancellationToken);
        }

        private async Task<CurrentUser> RequireAdminAsync(CancellationToken cancellationToken)
        {
            var user = await _currentUser.GetAsync(cancellationToken);
            if (!user.IsPrivileged)
            {
                throw new TimesheetLockedException("Chỉ admin mới được thực hiện thao tác này.");
            }
            return user;
        }

        private static void ValidateMonth(int year, int month)
        {
            if (month < 1 || month > 12 || year < 2000 || year > 2100)
            {
                throw new ArgumentException("Tháng hoặc năm không hợp lệ.");
            }
        }

        private Task<TimesheetPeriod?> FindPeriodAsync(int year, int month, CancellationToken cancellationToken) =>
            _unitOfWork.TimesheetPeriods.GetAll().FirstOrDefaultAsync(p => p.Year == year && p.Month == month, cancellationToken);

        private Task<TimesheetSubmission?> FindSubmissionAsync(Guid teacherId, int year, int month, CancellationToken cancellationToken) =>
            _unitOfWork.TimesheetSubmissions.GetAll().FirstOrDefaultAsync(s => s.TeacherId == teacherId && s.Year == year && s.Month == month, cancellationToken);
    }

    internal static class VietnamTime
    {
        /// <summary>Values read back from MySQL have no kind; mark them UTC so JSON carries the "Z" and browsers convert correctly.</summary>
        public static DateTime? AsUtc(DateTime? value) => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : null;

        public static string Format(DateTime utc)
        {
            TimeZoneInfo zone;
            try { zone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time"); }
            catch (TimeZoneNotFoundException)
            {
                try { zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"); }
                catch (TimeZoneNotFoundException) { zone = TimeZoneInfo.Utc; }
            }
            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);
            return local.ToString("HH:mm dd/MM/yyyy");
        }
    }
}
