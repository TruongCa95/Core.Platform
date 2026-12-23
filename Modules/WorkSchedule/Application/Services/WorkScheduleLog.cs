using BuildingBlocks.Audit;
using Domain.Entities.WorkSchedule;
using Domain.Enums;
using Modules.WorkSchedule.Application.Messages;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Application.Services
{
    /// <inheritdoc />
    public sealed class WorkScheduleLog : IWorkScheduleLog
    {
        private readonly IAuditTrail _audit;

        public WorkScheduleLog(IAuditTrail audit) => _audit = audit;

        public Task AddAsync(WorkScheduleAction action, Guid? orgUnitId, Guid? employeeId, string? sourceKey = null, Guid? ruleId = null,
            Guid? shiftId = null, string? before = null, string? after = null, string? reason = null, Guid? alsoNotifyEmployeeId = null,
            CancellationToken cancellationToken = default)
        {
            var summary = SummaryOf(action);
            return _audit.RecordAsync(new AuditRecord(
                WorkScheduleAuthorizationCatalog.ModuleCode, EntityTypeOf(action), sourceKey ?? (ruleId ?? shiftId)?.ToString(), action.ToString(), summary,
                orgUnitId, employeeId, before, after, reason,
                Notice: NoticeFor(action, summary, after ?? before),
                AlsoNotifyEmployeeIds: alsoNotifyEmployeeId is { } other ? new[] { other } : null), cancellationToken);
        }

        /// <summary>Only changes to someone's own schedule are told to them; shifts and reviewed warnings are not.</summary>
        private static AuditNotice? NoticeFor(WorkScheduleAction action, string summary, string? detail) =>
            action is WorkScheduleAction.ShiftCreated or WorkScheduleAction.ShiftUpdated or WorkScheduleAction.ConflictReviewed
                ? null
                : new AuditNotice(WorkScheduleMessages.NoticeType, WorkScheduleMessages.NoticeTitle,
                    string.Format(WorkScheduleMessages.NoticeMessage, summary, detail ?? string.Empty).TrimEnd(' ', ':'), "/work-schedule", "tab=mine");

        private static string EntityTypeOf(WorkScheduleAction action) => action switch
        {
            WorkScheduleAction.ShiftCreated or WorkScheduleAction.ShiftUpdated => nameof(WorkShift),
            WorkScheduleAction.RuleCreated or WorkScheduleAction.RuleEnded or WorkScheduleAction.RuleReplaced => nameof(WorkScheduleRule),
            _ => nameof(WorkScheduleEntry)
        };

        private static string SummaryOf(WorkScheduleAction action) => action switch
        {
            WorkScheduleAction.ShiftCreated => WorkScheduleMessages.ActionShiftCreated,
            WorkScheduleAction.ShiftUpdated => WorkScheduleMessages.ActionShiftUpdated,
            WorkScheduleAction.RuleCreated => WorkScheduleMessages.ActionRuleCreated,
            WorkScheduleAction.RuleEnded => WorkScheduleMessages.ActionRuleEnded,
            WorkScheduleAction.RuleReplaced => WorkScheduleMessages.ActionRuleReplaced,
            WorkScheduleAction.EntryCreated => WorkScheduleMessages.ActionEntryCreated,
            WorkScheduleAction.OccurrenceCancelled => WorkScheduleMessages.ActionOccurrenceCancelled,
            WorkScheduleAction.OccurrenceChanged => WorkScheduleMessages.ActionOccurrenceChanged,
            WorkScheduleAction.OccurrenceSubstituted => WorkScheduleMessages.ActionOccurrenceSubstituted,
            _ => WorkScheduleMessages.ActionConflictReviewed
        };

        public string Describe(WorkOccurrence session, string employeeName)
        {
            var text = string.Format(WorkScheduleMessages.LogSession, session.ShiftName, session.StartTime, session.EndTime, session.WorkDate, employeeName);
            return session.IsCancelled ? string.Format(WorkScheduleMessages.LogSessionCancelled, text) : text;
        }

        public string Describe(WorkScheduleRule rule, string employeeName) =>
            string.Format(WorkScheduleMessages.LogRule, rule.ShiftName, rule.StartTime, rule.EndTime, Days(rule.DaysOfWeek), rule.EffectiveFrom,
                rule.EffectiveTo is { } to ? string.Format(WorkScheduleMessages.LogRuleUntil, to) : string.Empty, employeeName);

        public string Describe(WorkShift shift) =>
            string.Format(WorkScheduleMessages.LogShift, shift.Name, shift.Code, shift.StartTime, shift.EndTime, shift.BreakMinutes, shift.TimeZoneId);

        /// <summary>Weekdays as the Vietnamese numbers of the days: 2 (Monday) to 7, and CN for Sunday.</summary>
        private static string Days(WorkDays days)
        {
            var order = new[] { (WorkDays.Monday, "2"), (WorkDays.Tuesday, "3"), (WorkDays.Wednesday, "4"), (WorkDays.Thursday, "5"),
                (WorkDays.Friday, "6"), (WorkDays.Saturday, "7"), (WorkDays.Sunday, "CN") };
            return string.Join(",", order.Where(d => days.HasFlag(d.Item1)).Select(d => d.Item2));
        }

    }
}
