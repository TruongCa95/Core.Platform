using System.Collections.Concurrent;
using Domain.Entities.WorkSchedule;
using Domain.Enums;
using Modules.WorkSchedule.Application.Messages;

namespace Modules.WorkSchedule.Application.Services
{
    /// <inheritdoc />
    public sealed class WorkScheduleCalculator : IWorkScheduleCalculator
    {
        private static readonly ConcurrentDictionary<string, TimeZoneInfo> Zones = new(StringComparer.Ordinal);

        public int MaxRangeDays => 93;

        public string RuleKey(Guid ruleId, DateTime day) => $"WS:rule:{ruleId}:{day:yyyy-MM-dd}";

        public string ManualKey(Guid entryId) => $"WS:manual:{entryId}";

        public void ValidateRange(DateTime from, DateTime to)
        {
            if (from.Date > to.Date) throw new ArgumentException(WorkScheduleMessages.RangeInvalid);
            if ((to.Date - from.Date).TotalDays + 1 > MaxRangeDays)
                throw new ArgumentException(string.Format(WorkScheduleMessages.RangeTooLong, MaxRangeDays));
        }

        public WorkTimes Resolve(DateTime workDate, TimeSpan startTime, TimeSpan endTime, int breakMinutes, string timeZoneId, bool strict = false)
        {
            if (startTime < TimeSpan.Zero || startTime >= TimeSpan.FromDays(1) || endTime < TimeSpan.Zero || endTime >= TimeSpan.FromDays(1))
                throw new ArgumentException(WorkScheduleMessages.TimeOfDayInvalid);
            var zone = FindZone(timeZoneId);
            var day = DateTime.SpecifyKind(workDate.Date, DateTimeKind.Unspecified);
            var startLocal = day + startTime;
            var endLocal = day + endTime;
            if (endTime <= startTime) endLocal = endLocal.AddDays(1);

            if (strict)
            {
                if (zone.IsInvalidTime(startLocal))
                    throw new ArgumentException(string.Format(WorkScheduleMessages.TimeDoesNotExist, startTime.ToString(@"hh\:mm"), workDate));
                if (zone.IsInvalidTime(endLocal))
                    throw new ArgumentException(string.Format(WorkScheduleMessages.TimeDoesNotExist, endTime.ToString(@"hh\:mm"), endLocal));
            }

            var startUtc = DateTime.SpecifyKind(startLocal - zone.GetUtcOffset(startLocal), DateTimeKind.Utc);
            var endUtc = DateTime.SpecifyKind(endLocal - zone.GetUtcOffset(endLocal), DateTimeKind.Utc);
            var minutes = (int)(endUtc - startUtc).TotalMinutes - breakMinutes;
            if (breakMinutes < 0 || minutes <= 0) throw new ArgumentException(WorkScheduleMessages.BreakTooLong);
            return new WorkTimes(startUtc, endUtc, minutes);
        }

        public IReadOnlyList<WorkOccurrence> Expand(IEnumerable<WorkScheduleRule> rules, IEnumerable<WorkScheduleEntry> entries, DateTime from, DateTime to)
        {
            ValidateRange(from, to);
            var first = from.Date;
            var last = to.Date;
            var stored = entries.Where(e => e.IsActive).ToList();
            var overrides = stored.Where(e => e.Origin == WorkEntryOrigin.Override).GroupBy(e => e.SourceKey).ToDictionary(g => g.Key, g => g.First());

            var result = new List<WorkOccurrence>();
            foreach (var rule in rules.Where(r => r.IsActive))
            {
                var start = rule.EffectiveFrom.Date > first ? rule.EffectiveFrom.Date : first;
                var end = rule.EffectiveTo is { } ruleEnd && ruleEnd.Date < last ? ruleEnd.Date : last;
                for (var day = start; day <= end; day = day.AddDays(1))
                {
                    if (!rule.DaysOfWeek.HasFlag(WorkDaysExtensions.Of(day.DayOfWeek))) continue;
                    var key = RuleKey(rule.Id, day);
                    result.Add(overrides.TryGetValue(key, out var exception) ? ToOccurrence(exception) : FromRule(rule, day, key));
                }
            }

            result.AddRange(stored
                .Where(e => e.Origin == WorkEntryOrigin.Manual && e.WorkDate.Date >= first && e.WorkDate.Date <= last)
                .Select(ToOccurrence));

            return result.OrderBy(o => o.StartUtc).ThenBy(o => o.EmployeeId).ThenBy(o => o.SourceKey, StringComparer.Ordinal).ToList();
        }

        public WorkOccurrence ToOccurrence(WorkScheduleEntry entry)
        {
            var times = Resolve(entry.WorkDate, entry.StartTime, entry.EndTime, entry.BreakMinutes, entry.TimeZoneId);
            return new WorkOccurrence(
                entry.SourceKey, entry.RuleId, true, entry.WorkDate.Date, entry.EmployeeId, entry.SubstitutedFromEmployeeId,
                entry.WorkShiftId, entry.ShiftName, entry.StartTime, entry.EndTime, entry.BreakMinutes, entry.TimeZoneId,
                entry.OrgUnitId, entry.PositionId, entry.Status, entry.CancelReason, entry.Note,
                times.StartUtc, times.EndUtc, times.PlannedMinutes);
        }

        private WorkOccurrence FromRule(WorkScheduleRule rule, DateTime day, string key)
        {
            var times = Resolve(day, rule.StartTime, rule.EndTime, rule.BreakMinutes, rule.TimeZoneId);
            return new WorkOccurrence(
                key, rule.Id, false, day, rule.EmployeeId, null, rule.WorkShiftId, rule.ShiftName, rule.StartTime, rule.EndTime,
                rule.BreakMinutes, rule.TimeZoneId, rule.OrgUnitId, rule.PositionId, WorkEntryStatus.Planned, null, rule.Note,
                times.StartUtc, times.EndUtc, times.PlannedMinutes);
        }

        private static TimeZoneInfo FindZone(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException(string.Format(WorkScheduleMessages.TimeZoneInvalid, id));
            if (Zones.TryGetValue(id, out var cached)) return cached;
            try
            {
                return Zones.GetOrAdd(id, TimeZoneInfo.FindSystemTimeZoneById(id));
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                throw new ArgumentException(string.Format(WorkScheduleMessages.TimeZoneInvalid, id));
            }
        }
    }
}
