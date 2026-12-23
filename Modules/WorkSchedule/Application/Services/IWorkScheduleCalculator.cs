using Domain.Entities.WorkSchedule;

namespace Modules.WorkSchedule.Application.Services
{
    /// <summary>
    /// The schedule arithmetic, with no database: where a shift falls in UTC, which sessions a set of rules and
    /// exceptions makes in a period, and the stable keys of those sessions. Asking twice for the same period with the
    /// same data gives the same answer, so nothing needs a background job.
    /// </summary>
    public interface IWorkScheduleCalculator
    {
        /// <summary>The most days one read may cover.</summary>
        int MaxRangeDays { get; }

        /// <summary>Key of the session a rule makes on <paramref name="day"/>: <c>WS:rule:{ruleId}:{yyyy-MM-dd}</c>.</summary>
        string RuleKey(Guid ruleId, DateTime day);

        /// <summary>Key of a one-off shift: <c>WS:manual:{entryId}</c>.</summary>
        string ManualKey(Guid entryId);

        /// <summary>
        /// Places a shift on a local day. An end at or before the start ends the next day. <paramref name="strict"/> refuses a
        /// clock time that does not exist (daylight-saving gap); otherwise it is read with the zone's standard offset.
        /// </summary>
        /// <exception cref="ArgumentException">The zone, the break or (strict) a clock time is invalid.</exception>
        WorkTimes Resolve(DateTime workDate, TimeSpan startTime, TimeSpan endTime, int breakMinutes, string timeZoneId, bool strict = false);

        /// <summary>Checks that a period is ordered and no longer than <see cref="MaxRangeDays"/>.</summary>
        /// <exception cref="ArgumentException">The period is not valid.</exception>
        void ValidateRange(DateTime from, DateTime to);

        /// <summary>
        /// The sessions of the period [from, to] (days of the start): rule sessions with the stored exceptions laid over
        /// them, plus the one-off shifts. Cancelled sessions are included so the day shows why nobody works it.
        /// </summary>
        IReadOnlyList<WorkOccurrence> Expand(IEnumerable<WorkScheduleRule> rules, IEnumerable<WorkScheduleEntry> entries, DateTime from, DateTime to);

        /// <summary>A stored entry as a session.</summary>
        WorkOccurrence ToOccurrence(WorkScheduleEntry entry);
    }
}
