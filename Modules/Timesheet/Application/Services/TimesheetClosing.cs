using BuildingBlocks.Helpers;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Domain.Repositories;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Contracts;
using Modules.Timesheet.Application.Messages;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Authorization;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Services
{
    /// <summary>Lookups, status and notifications shared by the month-closing commands and queries.</summary>
    public static class TimesheetClosing
    {
        public const string AdminOnly = TimesheetMessages.AdminOnly;

        public static Task<TimesheetPeriod?> FindPeriodAsync(IUnitOfWork unitOfWork, int year, int month, CancellationToken cancellationToken) =>
            unitOfWork.TimesheetPeriods.GetAll().FirstOrDefaultAsync(p => p.Year == year && p.Month == month, cancellationToken);

        public static Task<TimesheetSubmission?> FindSubmissionAsync(IUnitOfWork unitOfWork, Guid teacherId, int year, int month, CancellationToken cancellationToken) =>
            unitOfWork.TimesheetSubmissions.GetAll().FirstOrDefaultAsync(s => s.TeacherId == teacherId && s.Year == year && s.Month == month, cancellationToken);

        /// <summary>The caller's view of the month: lock, own submission, and what the screen offers them.</summary>
        public static async Task<MonthStatusDto> BuildStatusAsync(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IPermissionService permissions, int year, int month, CancellationToken cancellationToken,
            IApprovalRequests? approvals = null) =>
            (await BuildStatusesAsync(unitOfWork, currentUser, permissions, new[] { (year, month) }, cancellationToken, approvals))[0];

        /// <summary>
        /// <see cref="BuildStatusAsync"/> for several months at once, in the order given (each month once): one query for
        /// the periods, one for the caller's submissions and one permission check, whatever the number of months.
        /// </summary>
        public static async Task<List<MonthStatusDto>> BuildStatusesAsync(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IPermissionService permissions,
            IReadOnlyCollection<(int Year, int Month)> months, CancellationToken cancellationToken, IApprovalRequests? approvals = null)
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

            // The caller's own requests in the approval flow (none while the flow is off: the call finds no instance).
            IReadOnlyDictionary<string, ApprovalActiveInstance> flow = new Dictionary<string, ApprovalActiveInstance>();
            if (approvals != null && user.UserId is Guid me)
            {
                flow = await approvals.GetLatestDescribedAsync(
                    TimesheetMonthApprovalProcess.Type, wanted.Select(m => TimesheetMonthApprovalProcess.BusinessKey(me, m.Year, m.Month)).ToList(), cancellationToken);
            }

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
                    submits && TimesheetLockRules.CanSubmit(period?.LockAt != null, status),
                    user.UserId is Guid owner && flow.TryGetValue(TimesheetMonthApprovalProcess.BusinessKey(owner, m.Year, m.Month), out var request)
                        ? new MonthApprovalDto(request.Status.ToString(), request.LevelCount, request.CurrentLevelOrder, request.CurrentLevelLabel, request.EndReason, request.SubmittedOnBehalf)
                        : null);
            }).ToList();
        }

        /// <summary>Stages "the teacher handed the month in" (a new submission or a reopened one back to Submitted); returns the status before.</summary>
        public static async Task<TimesheetSubmissionStatus?> StageSubmittedAsync(
            IUnitOfWork unitOfWork, Guid teacherId, int year, int month, TimesheetSubmission? submission, string username, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var statusBefore = submission?.Status;
            if (submission == null)
            {
                await unitOfWork.TimesheetSubmissions.AddAsync(new TimesheetSubmission
                {
                    TeacherId = teacherId, Year = year, Month = month,
                    Status = TimesheetSubmissionStatus.Submitted, SubmittedAt = now,
                    CreatedBy = username, UpdatedBy = username,
                });
            }
            else
            {
                submission.Status = TimesheetSubmissionStatus.Submitted;
                submission.SubmittedAt = now;
                submission.FinalizedAt = null;
                submission.UpdatedBy = username;
                submission.UpdatedDate = now;
                await unitOfWork.TimesheetSubmissions.UpdateAsync(submission);
            }
            return statusBefore;
        }

        /// <summary>Tells the teacher; returns them (null when they are not a user of the tenant) so the caller can name them in the audit line.</summary>
        public static async Task<DirectoryUser?> NotifyTeacherAsync(
            IUserDirectory directory, INotificationService notifications, string tenantId, Guid teacherId, string type, string title, string message,
            int year, int month, CancellationToken cancellationToken)
        {
            var teacher = await directory.FindByIdAsync(tenantId, teacherId, cancellationToken);
            if (teacher == null) return null;
            await notifications.NotifyAsync(new[] { teacher }, new NotificationMessage(type, title, message, year, month, teacherId), cancellationToken);
            return teacher;
        }
    }
}
