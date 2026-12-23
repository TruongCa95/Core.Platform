using System.Text.RegularExpressions;
using BuildingBlocks.Authorization.Enforcement;
using Domain.Entities.WorkSchedule;
using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.WorkSchedule.Application.Messages;

namespace Modules.WorkSchedule.Application.Services
{
    /// <inheritdoc />
    public sealed class WorkOccurrenceResolver : IWorkOccurrenceResolver
    {
        private static readonly Regex RuleKey = new(@"^WS:rule:(?<id>[0-9a-fA-F\-]{36}):(?<day>\d{4}-\d{2}-\d{2})$", RegexOptions.Compiled);
        private static readonly Regex ManualKey = new(@"^WS:manual:(?<id>[0-9a-fA-F\-]{36})$", RegexOptions.Compiled);

        private readonly IUnitOfWork _unitOfWork;
        private readonly IWorkScheduleCalculator _calculator;

        public WorkOccurrenceResolver(IUnitOfWork unitOfWork, IWorkScheduleCalculator calculator)
        {
            _unitOfWork = unitOfWork;
            _calculator = calculator;
        }

        public async Task<ResolvedOccurrence> ResolveAsync(string sourceKey, UnitScope scope, CancellationToken cancellationToken = default)
        {
            var ruleMatch = RuleKey.Match(sourceKey);
            if (ruleMatch.Success && Guid.TryParse(ruleMatch.Groups["id"].Value, out var ruleId)
                && DateTime.TryParseExact(ruleMatch.Groups["day"].Value, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var day))
            {
                var rule = await _unitOfWork.WorkScheduleRules.GetListByCondition(r => r.Id == ruleId && r.IsActive).FirstOrDefaultAsync(cancellationToken);
                if (rule == null || !scope.Includes(rule.OrgUnitId) || !rule.RunsOn(day))
                    throw new KeyNotFoundException(WorkScheduleMessages.EntryNotFound);
                var entry = await _unitOfWork.WorkScheduleEntries.GetListByCondition(e => e.SourceKey == sourceKey && e.IsActive).FirstOrDefaultAsync(cancellationToken);
                var session = entry != null ? _calculator.ToOccurrence(entry) : _calculator.Expand(new[] { rule }, Array.Empty<WorkScheduleEntry>(), day, day).Single();
                return new ResolvedOccurrence(session, rule, entry);
            }

            var manualMatch = ManualKey.Match(sourceKey);
            if (manualMatch.Success)
            {
                var stored = await _unitOfWork.WorkScheduleEntries.GetListByCondition(e => e.SourceKey == sourceKey && e.IsActive && e.Origin == WorkEntryOrigin.Manual)
                    .FirstOrDefaultAsync(cancellationToken);
                if (stored == null || !scope.Includes(stored.OrgUnitId)) throw new KeyNotFoundException(WorkScheduleMessages.EntryNotFound);
                return new ResolvedOccurrence(_calculator.ToOccurrence(stored), null, stored);
            }

            throw new ArgumentException(WorkScheduleMessages.SourceKeyUnknown);
        }

        public async Task<WorkScheduleEntry> EditableEntryAsync(ResolvedOccurrence resolved, CancellationToken cancellationToken = default)
        {
            if (resolved.Entry != null) return resolved.Entry;
            var session = resolved.Session;
            var entry = new WorkScheduleEntry
            {
                SourceKey = session.SourceKey, Origin = WorkEntryOrigin.Override, RuleId = resolved.Rule?.Id, WorkDate = session.WorkDate,
                EmployeeId = session.EmployeeId, WorkShiftId = session.WorkShiftId, ShiftName = session.ShiftName, StartTime = session.StartTime,
                EndTime = session.EndTime, BreakMinutes = session.BreakMinutes, TimeZoneId = session.TimeZoneId, OrgUnitId = session.OrgUnitId,
                PositionId = session.PositionId, Status = WorkEntryStatus.Planned, Note = session.Note
            };
            await _unitOfWork.WorkScheduleEntries.AddAsync(entry);
            return entry;
        }
    }
}
