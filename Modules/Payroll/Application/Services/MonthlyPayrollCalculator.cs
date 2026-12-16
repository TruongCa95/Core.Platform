using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Services
{
    /// <summary>
    /// Pay per teacher and month with the arithmetic of the Chấm công page: each session is paid the rate of its
    /// level and student count, times the class's KPI factor of the month, plus the class allowance; tax is computed
    /// on the teacher's whole monthly gross with the teacher's tax rule of that month.
    /// </summary>
    public sealed class MonthlyPayrollCalculator : IMonthlyPayrollCalculator
    {
        private readonly IPayrollRates _rates;
        private readonly ITaxService _tax;
        private readonly IPayrollTimesheetSource _timesheets;

        public MonthlyPayrollCalculator(IPayrollRates rates, ITaxService tax, IPayrollTimesheetSource timesheets)
        {
            _rates = rates;
            _tax = tax;
            _timesheets = timesheets;
        }

        public async Task<IReadOnlyList<TeacherMonthPayroll>> ComputeAsync(int year, int? month, Guid? teacherId = null, CancellationToken cancellationToken = default)
        {
            var rangeStart = new DateTime(year, month ?? 1, 1);
            var rangeEnd = month.HasValue ? rangeStart.AddMonths(1) : rangeStart.AddYears(1);

            // Sessions are Timesheet's data: asked through the port, never read from its tables.
            var sessions = (await _timesheets.GetSessionsAsync(rangeStart, rangeEnd, teacherId, cancellationToken))
                .Where(x => x.TeacherId.HasValue).ToList();
            if (sessions.Count == 0) return Array.Empty<TeacherMonthPayroll>();

            var rates = await _rates.GetSessionRatesAsync(cancellationToken);
            var kpis = await _rates.GetKpiFactorsAsync(new[] { year }, cancellationToken);

            var groups = sessions.GroupBy(s => (TeacherId: s.TeacherId!.Value, s.Date.Year, s.Date.Month)).ToList();
            var plans = await _tax.ResolveAsync(groups.Select(g => ((Guid?)g.Key.TeacherId, g.Key.Year, g.Key.Month)), cancellationToken);

            return groups
                .Select(g =>
                {
                    var lines = g.GroupBy(s => (s.ClassroomId, s.ClassCode))
                        .Select(c =>
                        {
                            var kpi = kpis.TryGetValue((c.Key.ClassroomId, g.Key.Year, g.Key.Month), out var factor) ? factor : 1.0m;
                            var baseSalary = c.Sum(s => rates.For(s.Level, s.Students));
                            var allowance = c.Sum(s => s.Allowance);
                            return new PayrollLine(c.Key.ClassroomId, c.Key.ClassCode, c.Count(), baseSalary, kpi, allowance, baseSalary * kpi + allowance);
                        })
                        .OrderBy(l => l.ClassCode)
                        .ToList();
                    var gross = lines.Sum(l => l.Gross);
                    var plan = plans.TryGetValue((g.Key.TeacherId, g.Key.Year, g.Key.Month), out var found) ? found : TaxPlan.Fallback;
                    var tax = plan.Compute(gross);
                    return new TeacherMonthPayroll(g.Key.TeacherId, g.Key.Year, g.Key.Month, lines, g.Count(), gross, tax, gross - tax, plan.Label);
                })
                .OrderBy(p => p.Year).ThenBy(p => p.Month)
                .ToList();
        }
    }
}
