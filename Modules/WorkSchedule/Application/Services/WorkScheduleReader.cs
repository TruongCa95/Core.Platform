using BuildingBlocks.Authorization.Enforcement;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Modules.WorkSchedule.Application.Services
{
    /// <inheritdoc />
    public sealed class WorkScheduleReader : IWorkScheduleReader
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWorkScheduleCalculator _calculator;

        public WorkScheduleReader(IUnitOfWork unitOfWork, IWorkScheduleCalculator calculator)
        {
            _unitOfWork = unitOfWork;
            _calculator = calculator;
        }

        public async Task<IReadOnlyList<WorkOccurrence>> GetAsync(DateTime from, DateTime to, UnitScope scope, Guid? employeeId = null,
            CancellationToken cancellationToken = default)
        {
            _calculator.ValidateRange(from, to);
            if (scope.IsNone) return Array.Empty<WorkOccurrence>();
            var first = from.Date;
            var last = to.Date;
            var units = scope.Units.ToList();

            var entryQuery = _unitOfWork.WorkScheduleEntries.GetAll().Where(e => e.IsActive && e.WorkDate >= first && e.WorkDate <= last);
            if (!scope.IsAll) entryQuery = entryQuery.Where(e => units.Contains(e.OrgUnitId));
            var entries = await entryQuery.ToListAsync(cancellationToken);

            var ruleQuery = _unitOfWork.WorkScheduleRules.GetAll()
                .Where(r => r.IsActive && r.EffectiveFrom <= last && (r.EffectiveTo == null || r.EffectiveTo >= first));
            if (!scope.IsAll) ruleQuery = ruleQuery.Where(r => units.Contains(r.OrgUnitId));
            if (employeeId is { } person)
            {
                // A rule also reaches a person it was not made for, through an exception that hands one session to them.
                var viaException = entries.Where(e => e.RuleId != null && e.EmployeeId == person).Select(e => e.RuleId!.Value).Distinct().ToList();
                ruleQuery = ruleQuery.Where(r => r.EmployeeId == person || viaException.Contains(r.Id));
            }
            var rules = await ruleQuery.ToListAsync(cancellationToken);

            var sessions = _calculator.Expand(rules, entries, first, last);
            return employeeId is { } only ? sessions.Where(s => s.EmployeeId == only).ToList() : sessions;
        }
    }
}
