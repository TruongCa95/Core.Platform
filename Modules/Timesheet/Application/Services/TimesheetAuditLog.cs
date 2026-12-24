using BuildingBlocks.Audit;
using BuildingBlocks.Helpers;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Modules.Timesheet.Application.Messages;
using Modules.Timesheet.Authorization;

namespace Modules.Timesheet.Application.Services
{
    /// <summary>
    /// Words the month-closing changes in Vietnamese and hands them to the audit trail. No notice is attached: the closing
    /// handlers already tell the teacher and the approvers themselves (and the bell opens the month from year and month).
    /// </summary>
    public sealed class TimesheetAuditLog
    {
        private readonly IAuditTrail _audit;

        public TimesheetAuditLog(IAuditTrail audit) => _audit = audit;

        /// <summary>A teacher's month moved to <paramref name="after"/> (Submitted, Finalized or Reopened).</summary>
        public Task SubmissionAsync(Guid teacherId, string? teacherName, int year, int month, TimesheetSubmissionStatus? before,
            TimesheetSubmissionStatus after, CancellationToken cancellationToken, string? reason = null)
        {
            var name = string.IsNullOrWhiteSpace(teacherName) ? TimesheetMessages.AuditUnknownTeacher : teacherName;
            var (action, text) = after switch
            {
                TimesheetSubmissionStatus.Submitted => (TimesheetAuditActions.Submitted, TimesheetMessages.AuditSubmitted),
                TimesheetSubmissionStatus.Finalized => (TimesheetAuditActions.Finalized, TimesheetMessages.AuditFinalized),
                _ => (TimesheetAuditActions.Reopened, TimesheetMessages.AuditReopened)
            };
            return _audit.RecordAsync(new AuditRecord(
                TimesheetAuthorizationCatalog.ModuleCode, nameof(TimesheetSubmission), string.Format(TimesheetMessages.AuditMonthKey, teacherId, year, month),
                action, string.Format(text, name, month, year),
                Before: string.Format(TimesheetMessages.AuditStatusState, before?.ToString() ?? TimesheetMessages.AuditStatusNone),
                After: string.Format(TimesheetMessages.AuditStatusState, after), Reason: reason), cancellationToken);
        }

        /// <summary>The closing date of a month was set, moved or removed.</summary>
        public Task PeriodLockAsync(int year, int month, DateTime? before, DateTime? after, CancellationToken cancellationToken) =>
            _audit.RecordAsync(new AuditRecord(
                TimesheetAuthorizationCatalog.ModuleCode, nameof(TimesheetPeriod), string.Format(TimesheetMessages.AuditPeriodKey, year, month),
                TimesheetAuditActions.PeriodLockSet,
                after is { } at ? string.Format(TimesheetMessages.AuditPeriodLockSet, month, year, VietnamTime.Format(at))
                    : string.Format(TimesheetMessages.AuditPeriodLockCleared, month, year),
                Before: string.Format(TimesheetMessages.AuditPeriodLockState, before is { } b ? VietnamTime.Format(b) : TimesheetMessages.AuditPeriodLockNone),
                After: string.Format(TimesheetMessages.AuditPeriodLockState, after is { } a ? VietnamTime.Format(a) : TimesheetMessages.AuditPeriodLockNone)),
                cancellationToken);
    }
}
