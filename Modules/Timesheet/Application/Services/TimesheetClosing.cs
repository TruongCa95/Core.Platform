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
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IPermissionService permissions, int year, int month, CancellationToken cancellationToken)
        {
            var user = await currentUser.GetAsync(cancellationToken);
            var period = await FindPeriodAsync(unitOfWork, year, month, cancellationToken);
            var locked = period?.IsLocked(DateTime.UtcNow) == true;
            var status = user.UserId is Guid id ? (await FindSubmissionAsync(unitOfWork, id, year, month, cancellationToken))?.Status : null;
            // What the screen offers follows the caller's permissions (the old role rule while enforcement is off).
            var reviewsSubmissions = await permissions.HasAsync(TimesheetAuthorizationCatalog.SubmissionView, cancellationToken);
            var editsLockedMonths = await permissions.HasAsync(TimesheetAuthorizationCatalog.LockedEdit, cancellationToken);
            var submits = await permissions.HasAsync(TimesheetAuthorizationCatalog.Submit, cancellationToken);

            return new MonthStatusDto(
                year, month, period?.LockAt.AsUtc(), locked, reviewsSubmissions,
                status?.ToString(),
                TimesheetLockRules.CanEdit(editsLockedMonths, locked, status),
                submits && TimesheetLockRules.CanSubmit(period?.LockAt != null, status));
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
