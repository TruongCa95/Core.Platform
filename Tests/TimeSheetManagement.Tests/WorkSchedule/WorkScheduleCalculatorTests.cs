using Domain.Entities.WorkSchedule;
using Domain.Enums;
using Modules.WorkSchedule.Application.Services;
using Xunit;

namespace TimeSheetManagement.Tests.WorkSchedule;

/// <summary>Plan 02-work-schedule-plan.md, sections 5 and 7: how rules, exceptions and one-off shifts become sessions.</summary>
public sealed class WorkScheduleCalculatorTests
{
    private const string Vietnam = "Asia/Ho_Chi_Minh";
    private static readonly Guid Unit = Guid.NewGuid();
    private static readonly Guid Position = Guid.NewGuid();
    private static readonly Guid An = Guid.NewGuid();
    private static readonly Guid Binh = Guid.NewGuid();

    private readonly WorkScheduleCalculator _calculator = new();

    private static WorkScheduleRule Rule(Guid employee, WorkDays days, string from, string? to, string start = "08:00", string end = "12:00",
        int breakMinutes = 0, string zone = Vietnam) => new()
    {
        EmployeeId = employee, DaysOfWeek = days, EffectiveFrom = DateTime.Parse(from), EffectiveTo = to == null ? null : DateTime.Parse(to),
        ShiftName = "Ca", StartTime = TimeSpan.Parse(start), EndTime = TimeSpan.Parse(end), BreakMinutes = breakMinutes, TimeZoneId = zone,
        OrgUnitId = Unit, PositionId = Position
    };

    private static WorkScheduleEntry Override(WorkScheduleRule rule, string day, Action<WorkScheduleEntry> change)
    {
        var entry = new WorkScheduleEntry
        {
            SourceKey = new WorkScheduleCalculator().RuleKey(rule.Id, DateTime.Parse(day)), Origin = WorkEntryOrigin.Override, RuleId = rule.Id,
            WorkDate = DateTime.Parse(day), EmployeeId = rule.EmployeeId, ShiftName = rule.ShiftName, StartTime = rule.StartTime, EndTime = rule.EndTime,
            BreakMinutes = rule.BreakMinutes, TimeZoneId = rule.TimeZoneId, OrgUnitId = rule.OrgUnitId, PositionId = rule.PositionId
        };
        change(entry);
        return entry;
    }

    private IReadOnlyList<WorkOccurrence> Expand(IEnumerable<WorkScheduleRule> rules, IEnumerable<WorkScheduleEntry> entries, string from, string to) =>
        _calculator.Expand(rules, entries, DateTime.Parse(from), DateTime.Parse(to));

    // ---- Example A: weekly rule ---------------------------------------------------------------------------------

    [Fact]
    public void AWeeklyRuleMakesOneSessionOnEachChosenWeekdayAndNothingInTheStoredTable()
    {
        var rule = Rule(An, WorkDays.Monday | WorkDays.Wednesday | WorkDays.Friday, "2026-01-06", null);

        // 12 to 18 January 2026 is Monday to Sunday.
        var week = Expand(new[] { rule }, Array.Empty<WorkScheduleEntry>(), "2026-01-12", "2026-01-18");

        Assert.Equal(
            new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday },
            week.Select(o => o.WorkDate.DayOfWeek).ToArray());
        Assert.Equal(new[] { 12, 14, 16 }, week.Select(o => o.WorkDate.Day).ToArray());
    }

    [Fact]
    public void ARuleIsLimitedByItsEffectiveDates()
    {
        var rule = Rule(An, WorkDays.All, "2026-01-10", "2026-01-12");

        var days = Expand(new[] { rule }, Array.Empty<WorkScheduleEntry>(), "2026-01-01", "2026-01-31");

        Assert.Equal(new[] { 10, 11, 12 }, days.Select(o => o.WorkDate.Day).ToArray());
    }

    [Fact]
    public void ARuleWithoutAnyMatchingDayMakesNothing()
    {
        var rule = Rule(An, WorkDays.Saturday, "2026-01-12", "2026-01-16");   // Monday to Friday only

        Assert.Empty(Expand(new[] { rule }, Array.Empty<WorkScheduleEntry>(), "2026-01-01", "2026-01-31"));
    }

    [Fact]
    public void ASwitchedOffRuleAndAnEmptyPeriodGiveAnEmptyList()
    {
        var rule = Rule(An, WorkDays.All, "2026-01-01", null);
        rule.IsActive = false;

        Assert.Empty(Expand(new[] { rule }, Array.Empty<WorkScheduleEntry>(), "2026-01-01", "2026-01-07"));
        Assert.Empty(Expand(Array.Empty<WorkScheduleRule>(), Array.Empty<WorkScheduleEntry>(), "2026-01-01", "2026-01-07"));
    }

    [Fact]
    public void ARuleRunsAcrossMonthAndYearBoundaries()
    {
        var rule = Rule(An, WorkDays.Wednesday, "2026-01-01", null);

        var days = Expand(new[] { rule }, Array.Empty<WorkScheduleEntry>(), "2026-12-20", "2027-01-10");

        Assert.Equal(new[] { "2026-12-23", "2026-12-30", "2027-01-06" }.Select(DateTime.Parse), days.Select(o => o.WorkDate));
    }

    [Fact]
    public void SeveralShiftsOfOnePersonOnOneDayAreAllKept()
    {
        var morning = Rule(An, WorkDays.Monday, "2026-01-01", null, "08:00", "12:00");
        var evening = Rule(An, WorkDays.Monday, "2026-01-01", null, "17:00", "21:00");

        var day = Expand(new[] { evening, morning }, Array.Empty<WorkScheduleEntry>(), "2026-01-05", "2026-01-05");

        Assert.Equal(2, day.Count);
        Assert.Equal(new[] { TimeSpan.FromHours(8), TimeSpan.FromHours(17) }, day.Select(o => o.StartTime).ToArray());
    }

    // ---- Example B / C / D: exceptions --------------------------------------------------------------------------

    [Fact]
    public void ACancelledSessionStaysInTheListWithItsReasonAndOthersAreUntouched()
    {
        var rule = Rule(An, WorkDays.Monday | WorkDays.Wednesday | WorkDays.Friday, "2026-01-06", null);
        var cancel = Override(rule, "2026-01-14", e => { e.Status = WorkEntryStatus.Cancelled; e.CancelReason = "An nghỉ ốm"; });

        var week = Expand(new[] { rule }, new[] { cancel }, "2026-01-12", "2026-01-18");

        Assert.Equal(3, week.Count);
        var cancelled = Assert.Single(week, o => o.IsCancelled);
        Assert.Equal(14, cancelled.WorkDate.Day);
        Assert.Equal("An nghỉ ốm", cancelled.CancelReason);
        Assert.True(cancelled.IsException);
        Assert.All(week.Where(o => !o.IsCancelled), o => Assert.False(o.IsException));
    }

    [Fact]
    public void ASubstituteMovesTheSessionToAnotherPersonAndKeepsItsKey()
    {
        var rule = Rule(An, WorkDays.Friday, "2026-01-06", null);
        var original = Expand(new[] { rule }, Array.Empty<WorkScheduleEntry>(), "2026-01-16", "2026-01-16").Single();
        var substitute = Override(rule, "2026-01-16", e => { e.EmployeeId = Binh; e.SubstitutedFromEmployeeId = An; });

        var replaced = Expand(new[] { rule }, new[] { substitute }, "2026-01-16", "2026-01-16").Single();

        Assert.Equal(original.SourceKey, replaced.SourceKey);
        Assert.Equal(Binh, replaced.EmployeeId);
        Assert.Equal(An, replaced.SubstitutedFromEmployeeId);
    }

    [Fact]
    public void ChangedHoursAreUsedForThatDayOnly()
    {
        var rule = Rule(An, WorkDays.Monday, "2026-01-05", null, "08:00", "12:00");
        var later = Override(rule, "2026-01-12", e => { e.StartTime = TimeSpan.FromHours(9); e.EndTime = TimeSpan.FromHours(13); });

        var days = Expand(new[] { rule }, new[] { later }, "2026-01-05", "2026-01-19");

        Assert.Equal(new[] { 8, 9, 8 }, days.Select(o => (int)o.StartTime.TotalHours).ToArray());
    }

    [Fact]
    public void AnInactiveStoredEntryIsIgnored()
    {
        var rule = Rule(An, WorkDays.Monday, "2026-01-05", null);
        var cancel = Override(rule, "2026-01-05", e => { e.Status = WorkEntryStatus.Cancelled; e.IsActive = false; });

        var day = Expand(new[] { rule }, new[] { cancel }, "2026-01-05", "2026-01-05").Single();

        Assert.False(day.IsCancelled);
    }

    [Fact]
    public void AnEditedRuleIsEndedAndReplacedSoOldMonthsKeepTheirKeysAndHours()
    {
        // Example D: from 1 Feb the person works the afternoon; January is left as it was.
        var oldRule = Rule(An, WorkDays.Monday, "2026-01-05", "2026-01-31", "08:00", "12:00");
        var newRule = Rule(An, WorkDays.Monday, "2026-02-01", null, "13:00", "17:00");

        var days = Expand(new[] { oldRule, newRule }, Array.Empty<WorkScheduleEntry>(), "2026-01-26", "2026-02-09");

        Assert.Equal(new[] { "2026-01-26", "2026-02-02", "2026-02-09" }.Select(DateTime.Parse), days.Select(o => o.WorkDate));
        Assert.Equal(new[] { 8, 13, 13 }, days.Select(o => (int)o.StartTime.TotalHours).ToArray());
        Assert.Equal(oldRule.Id, days[0].RuleId);
        Assert.Equal(newRule.Id, days[1].RuleId);
    }

    [Fact]
    public void OneOffShiftsAreAddedInsideThePeriodOnly()
    {
        var inside = new WorkScheduleEntry
        {
            Origin = WorkEntryOrigin.Manual, WorkDate = DateTime.Parse("2026-01-10"), EmployeeId = An, ShiftName = "Trực", StartTime = TimeSpan.FromHours(9),
            EndTime = TimeSpan.FromHours(11), TimeZoneId = Vietnam, OrgUnitId = Unit, PositionId = Position
        };
        inside.SourceKey = _calculator.ManualKey(inside.Id);
        var outside = new WorkScheduleEntry
        {
            Origin = WorkEntryOrigin.Manual, WorkDate = DateTime.Parse("2026-02-10"), EmployeeId = An, ShiftName = "Trực", StartTime = TimeSpan.FromHours(9),
            EndTime = TimeSpan.FromHours(11), TimeZoneId = Vietnam, OrgUnitId = Unit, PositionId = Position
        };
        outside.SourceKey = _calculator.ManualKey(outside.Id);

        var days = Expand(Array.Empty<WorkScheduleRule>(), new[] { inside, outside }, "2026-01-01", "2026-01-31");

        Assert.Equal(inside.SourceKey, days.Single().SourceKey);
        Assert.StartsWith("WS:manual:", days.Single().SourceKey);
    }

    // ---- Keys and repeatability ---------------------------------------------------------------------------------

    [Fact]
    public void ARuleSessionKeyNamesTheRuleAndTheLocalDay()
    {
        var id = Guid.NewGuid();

        Assert.Equal($"WS:rule:{id}:2026-01-15", _calculator.RuleKey(id, new DateTime(2026, 1, 15, 22, 30, 0)));
    }

    [Fact]
    public void ReadingTheSamePeriodTwiceGivesTheSameSessionsAndKeys()
    {
        var rule = Rule(An, WorkDays.All, "2026-01-01", null);
        var cancel = Override(rule, "2026-01-03", e => e.Status = WorkEntryStatus.Cancelled);

        var first = Expand(new[] { rule }, new[] { cancel }, "2026-01-01", "2026-03-31");
        var second = Expand(new[] { rule }, new[] { cancel }, "2026-01-01", "2026-03-31");

        Assert.Equal(first, second);
        Assert.Equal(first.Count, first.Select(o => o.SourceKey).Distinct().Count());
    }

    // ---- Times, overnight, time zones ---------------------------------------------------------------------------

    [Fact]
    public void VietnamTimeIsSevenHoursAheadOfUtcAndTheBreakIsNotPaid()
    {
        var times = _calculator.Resolve(DateTime.Parse("2026-01-15"), TimeSpan.FromHours(8), TimeSpan.FromHours(12), 30, Vietnam);

        Assert.Equal(new DateTime(2026, 1, 15, 1, 0, 0, DateTimeKind.Utc), times.StartUtc);
        Assert.Equal(new DateTime(2026, 1, 15, 5, 0, 0, DateTimeKind.Utc), times.EndUtc);
        Assert.Equal(210, times.PlannedMinutes);
    }

    [Fact]
    public void ALocalDayCanBeAnotherUtcDay()
    {
        var times = _calculator.Resolve(DateTime.Parse("2026-01-15"), TimeSpan.FromHours(5), TimeSpan.FromHours(9), 0, Vietnam);

        Assert.Equal(new DateTime(2026, 1, 14, 22, 0, 0, DateTimeKind.Utc), times.StartUtc);
    }

    [Fact]
    public void ANightShiftEndsTheNextDayAndBelongsToTheStartDay()
    {
        // Example E: night guard, Saturday 28/12 22:00 to 29/12 06:00.
        var rule = Rule(An, WorkDays.Saturday, "2026-01-01", null, "22:00", "06:00");

        var night = Expand(new[] { rule }, Array.Empty<WorkScheduleEntry>(), "2026-12-26", "2026-12-26").Single();

        Assert.True(night.IsOvernight);
        Assert.Equal(new DateTime(2026, 12, 26), night.WorkDate);
        Assert.Equal(new DateTime(2026, 12, 26, 15, 0, 0, DateTimeKind.Utc), night.StartUtc);
        Assert.Equal(new DateTime(2026, 12, 26, 23, 0, 0, DateTimeKind.Utc), night.EndUtc);   // 27/12 06:00 local
        Assert.Equal(480, night.PlannedMinutes);
    }

    [Fact]
    public void ANightShiftOfThe31stBelongsToDecemberEvenThoughItEndsInJanuary()
    {
        var rule = Rule(An, WorkDays.All, "2026-12-31", "2026-12-31", "22:00", "06:00");

        var night = Expand(new[] { rule }, Array.Empty<WorkScheduleEntry>(), "2026-12-01", "2026-12-31").Single();

        Assert.Equal(12, night.WorkDate.Month);
        Assert.Equal(1, TimeZoneInfo.ConvertTimeFromUtc(night.EndUtc, TimeZoneInfo.FindSystemTimeZoneById(Vietnam)).Month);
    }

    [Fact]
    public void ANightShiftOverlapsAnEarlyShiftOfTheNextMorning()
    {
        var night = _calculator.Resolve(DateTime.Parse("2026-12-28"), TimeSpan.FromHours(22), TimeSpan.FromHours(6), 0, Vietnam);
        var early = _calculator.Resolve(DateTime.Parse("2026-12-29"), TimeSpan.FromHours(5), TimeSpan.FromHours(9), 0, Vietnam);
        var later = _calculator.Resolve(DateTime.Parse("2026-12-29"), TimeSpan.FromHours(6), TimeSpan.FromHours(9), 0, Vietnam);

        var occurrence = Expand(new[] { Rule(An, WorkDays.All, "2026-12-28", "2026-12-28", "22:00", "06:00") },
            Array.Empty<WorkScheduleEntry>(), "2026-12-28", "2026-12-28").Single();

        Assert.True(occurrence.Overlaps(early.StartUtc, early.EndUtc));
        Assert.False(occurrence.Overlaps(later.StartUtc, later.EndUtc));   // touching ends do not overlap
        Assert.Equal(night.StartUtc, occurrence.StartUtc);
    }

    [Fact]
    public void AClockTimeInTheSpringForwardGapIsRefusedWhenSavingButStillReadable()
    {
        var gapDay = DateTime.Parse("2027-03-14");   // New York: 02:00 to 03:00 does not exist

        var error = Assert.Throws<ArgumentException>(() =>
            _calculator.Resolve(gapDay, new TimeSpan(2, 30, 0), new TimeSpan(4, 0, 0), 0, "America/New_York", strict: true));
        Assert.Contains("không tồn tại", error.Message);

        var lenient = _calculator.Resolve(gapDay, new TimeSpan(2, 30, 0), new TimeSpan(4, 0, 0), 0, "America/New_York");
        Assert.True(lenient.EndUtc > lenient.StartUtc);
    }

    [Fact]
    public void UtcFollowsTheZonesDaylightSavingRules()
    {
        var winter = _calculator.Resolve(DateTime.Parse("2027-01-15"), TimeSpan.FromHours(9), TimeSpan.FromHours(10), 0, "America/New_York");
        var summer = _calculator.Resolve(DateTime.Parse("2027-07-15"), TimeSpan.FromHours(9), TimeSpan.FromHours(10), 0, "America/New_York");

        Assert.Equal(14, winter.StartUtc.Hour);   // UTC-5
        Assert.Equal(13, summer.StartUtc.Hour);   // UTC-4
    }

    [Theory]
    [InlineData("Not/AZone")]
    [InlineData("")]
    public void AnUnknownTimeZoneIsRefused(string zone) =>
        Assert.Throws<ArgumentException>(() => _calculator.Resolve(DateTime.Parse("2026-01-01"), TimeSpan.FromHours(8), TimeSpan.FromHours(9), 0, zone));

    [Theory]
    [InlineData(60)]    // a break as long as the shift
    [InlineData(90)]
    [InlineData(-1)]
    public void ABreakMustBeShorterThanTheShift(int breakMinutes) =>
        Assert.Throws<ArgumentException>(() => _calculator.Resolve(DateTime.Parse("2026-01-01"), TimeSpan.FromHours(8), TimeSpan.FromHours(9), breakMinutes, Vietnam));

    // ---- Range --------------------------------------------------------------------------------------------------

    [Fact]
    public void ARangeOfMoreThanNinetyThreeDaysOrBackwardsIsRefused()
    {
        _calculator.ValidateRange(DateTime.Parse("2026-01-01"), DateTime.Parse("2026-04-03"));   // exactly 93 days
        Assert.Throws<ArgumentException>(() => _calculator.ValidateRange(DateTime.Parse("2026-01-01"), DateTime.Parse("2026-04-04")));
        Assert.Throws<ArgumentException>(() => _calculator.ValidateRange(DateTime.Parse("2026-01-02"), DateTime.Parse("2026-01-01")));
    }
}
