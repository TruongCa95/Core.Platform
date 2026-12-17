using BuildingBlocks.Helpers;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Domain.Entities.TimeSheet;
using Domain.Repositories;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Authorization;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Services
{
    /// <summary>Lookups, status and notifications shared by the month-closing commands and queries.</summary>
    public static class TimesheetClosing
    {
        public const string AdminOnly = "Chỉ admin mới được thực hiện thao tác này.";

        public static Task<TimesheetPeriod?> FindPeriodAsync(IUnitOfWork unitOfWork, int year, int month, CancellationToken cancellationToken) =>
            unitOfWork.TimesheetPeriods.GetAll().FirstOrDefaultAsync(p => p.Year == year && p.Month == month, cancellationToken);

        public static Task<TimesheetSubmission?> FindSubmissionAsync(IUnitOfWork unitOfWork, Guid teacherId, int year, int month, CancellationToken cancellationToken) =>
            unitOfWork.TimesheetSubmissions.GetAll().FirstOrDefaultAsync(s => s.TeacherId == teacherId && s.Year == year && s.Month == month, cancellationToken);

        /// <summary>The caller's view of the month: lock, own submission, and what the screen offers them.</summary>
        public static async Task<MonthStatusDto> BuildStatusAsync(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IPermissionService permissions, int year, int month, CancellationToken cancellationToken) =>
            (await BuildStatusesAsync(unitOfWork, currentUser, permissions, new[] { (year, month) }, cancellationToken))[0];

        /// <summary>
        /// <see cref="BuildStatusAsync"/> for several months at once, in the order given (each month once): one query for
        /// the periods, one for the caller's submissions and one permission check, whatever the number of months.
        /// </summary>
        public static async Task<List<MonthStatusDto>> BuildStatusesAsync(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IPermissionService permissions,
            IReadOnlyCollection<(int Year, int Month)> months, CancellationToken cancellationToken)
        {
            var wanted = months.Distinct().ToList();
            var years = wanted.Select(m => m.Year).Distinct().ToList();
            var user = await currentUser.GetAsync(cancellationToken);

            // Whole years are read and matched in memory: a handful of rows per year, and a simple IN on one column.
            var periods = (await unitOfWork.TimesheetPeriods.GetAll().Where(p => years.Contains(p.Year)).ToListAsync(cancellationToken))
                .GroupBy(p => CalendarMonth.Key(p.Year, p.Month))
                .ToDictionary(g => g.Key, g => g.First());
            var submissions = user.UserId is Guid id
                ? (await unitOfWork.TimesheetSubmissions.GetAll().Where(s => s.TeacherId == id && years.Contains(s.Year)).ToListAsync(cancellationToken))
                    .GroupBy(s => CalendarMonth.Key(s.Year, s.Month))
                    .ToDictionary(g => g.Key, g => g.First())
                : new Dictionary<int, TimesheetSubmission>();

            // What the screen offers follows the caller's permissions (the old role rule while enforcement is off).
            var reviewsSubmissions = await permissions.HasAsync(TimesheetAuthorizationCatalog.SubmissionView, cancellationToken);
            var editsLockedMonths = await permissions.HasAsync(TimesheetAuthorizationCatalog.LockedEdit, cancellationToken);
            var submits = await permissions.HasAsync(TimesheetAuthorizationCatalog.Submit, cancellationToken);

            var now = DateTime.UtcNow;
            return wanted.Select(m =>
            {
                var key = CalendarMonth.Key(m.Year, m.Month);
                var period = periods.GetValueOrDefault(key);
                var locked = period?.IsLocked(now) == true;
                var status = submissions.GetValueOrDefault(key)?.Status;
                return new MonthStatusDto(
                    m.Year, m.Month, period?.LockAt.AsUtc(), locked, reviewsSubmissions,
                    status?.ToString(),
                    TimesheetLockRules.CanEdit(editsLockedMonths, locked, status),
                    submits && TimesheetLockRules.CanSubmit(period?.LockAt != null, status));
            }).ToList();
        }

        public static async Task NotifyTeacherAsync(
            IUserDirectory directory, INotificationService notifications, string tenantId, Guid teacherId, string type, string title, string message,
            int year, int month, CancellationToken cancellationToken)
        {
            var teacher = await directory.FindByIdAsync(tenantId, teacherId, cancellationToken);
            if (teacher == null) return;
            await notifications.NotifyAsync(new[] { teacher }, new NotificationMessage(type, title, message, year, month, teacherId), cancellationToken);
        }
    }
}
