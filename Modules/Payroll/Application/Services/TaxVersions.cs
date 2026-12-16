using BuildingBlocks.Helpers;
using System.Globalization;
using System.Text.Json;
using Domain.Entities.Payroll;
using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Services
{
    /// <summary>
    /// Rules shared by the tax commands and queries. Tax rules and teacher profiles are versions by month: a version
    /// applies from its month until the next one. Payroll is computed when it is viewed, so changing a version changes
    /// every month it covers, past months included. Only months locked in Chốt công are protected: a change is refused
    /// when it would change what applies to one of them.
    /// </summary>
    public static class TaxVersions
    {
        public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        /// <summary>A version reduced to what the lock check compares: when it starts and what it means.</summary>
        public sealed record TaxVersion(Guid Id, int Start, string Meaning);

        public static int Ym(int year, int month) => CalendarMonth.Key(year, month);

        public static string MonthLabel(int ym) => CalendarMonth.Label(ym);

        /// <summary>This month in Vietnam.</summary>
        public static int CurrentYm() => CalendarMonth.CurrentKey();

        public static IReadOnlyList<TaxBracket> ReadBrackets(string json)
        {
            try { return JsonSerializer.Deserialize<List<TaxBracket>>(string.IsNullOrWhiteSpace(json) ? "[]" : json, Json) ?? new(); }
            catch (JsonException) { return Array.Empty<TaxBracket>(); }
        }

        public static string WriteBrackets(IEnumerable<TaxBracket> brackets) => JsonSerializer.Serialize(brackets, Json);

        /// <summary>Months locked in Chốt công as of now, as yyyymm, ascending.</summary>
        public static async Task<IReadOnlyList<int>> LockedMonthsAsync(IPayrollTimesheetSource timesheets, CancellationToken cancellationToken)
        {
            var months = await timesheets.GetLockedMonthsAsync(cancellationToken);
            return months.Select(m => Ym(m.Year, m.Month)).Distinct().OrderBy(x => x).ToList();
        }

        /// <summary>The version in force in a month: the latest one starting on or before it.</summary>
        public static TaxVersion? InForce(IEnumerable<TaxVersion> versions, int ym) =>
            versions.Where(v => v.Start <= ym).OrderByDescending(v => v.Start).FirstOrDefault();

        /// <summary>Refuses a change when a locked month would end up under a version that means something else.</summary>
        public static void EnsureLockedMonthsUnchanged(
            IReadOnlyList<int> lockedMonths, IReadOnlyList<TaxVersion> before, IReadOnlyList<TaxVersion> after, string what)
        {
            foreach (var ym in lockedMonths)
            {
                if (InForce(before, ym)?.Meaning != InForce(after, ym)?.Meaning)
                    throw new ArgumentException(
                        $"Tháng {MonthLabel(ym)} đã chốt công nên không đổi được {what} áp dụng cho tháng đó. " +
                        $"Nếu thật sự cần sửa, hãy mở khóa tháng {MonthLabel(ym)} ở mục Chốt công trước.");
            }
        }

        /// <summary>
        /// Whether a version can still be changed: no locked month lies between its start and the next version's start.
        /// <paramref name="starts"/> are the starts of all versions of the same series.
        /// </summary>
        public static bool IsEditable(int start, IEnumerable<int> starts, IReadOnlyList<int> lockedMonths)
        {
            var next = starts.Where(s => s > start).DefaultIfEmpty(int.MaxValue).Min();
            return !lockedMonths.Any(ym => ym >= start && ym < next);
        }

        public static string RuleMeaning(
            TaxMethod method, decimal rate, decimal? threshold, decimal personal, decimal dependent, IEnumerable<TaxBracket> brackets)
        {
            static string N(decimal? value) => value?.ToString("0.##########", CultureInfo.InvariantCulture) ?? "-";
            var bands = string.Join(";", brackets.Select(b => $"{N(b.UpTo)}:{N(b.Rate)}"));
            return $"{method}|{N(rate)}|{N(threshold)}|{N(personal)}|{N(dependent)}|{bands}";
        }

        public static TaxVersion ToVersion(TaxRule rule) => new(
            rule.Id, Ym(rule.EffectiveYear, rule.EffectiveMonth),
            RuleMeaning(rule.Method, rule.Rate, rule.Threshold, rule.PersonalDeduction, rule.DependentDeduction, ReadBrackets(rule.BracketsJson)));

        public static string ProfileMeaning(Guid contractTypeId, int dependents) => $"{contractTypeId}|{dependents}";

        public static TaxVersion ToVersion(TeacherTaxProfile profile) => new(
            profile.Id, Ym(profile.EffectiveYear, profile.EffectiveMonth), ProfileMeaning(profile.ContractTypeId, profile.Dependents));
    }
}
