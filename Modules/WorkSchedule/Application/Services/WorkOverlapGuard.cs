using System.Data;
using BuildingBlocks.Authorization.Enforcement;
using Domain.Entities.WorkSchedule;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.WorkSchedule.Application.Messages;

namespace Modules.WorkSchedule.Application.Services
{
    /// <inheritdoc />
    public sealed class WorkOverlapGuard : IWorkOverlapGuard
    {
        private const int FirstWindowDays = 91;
        private const int LaterWindowDays = 14;
        private const int MaxLaterWindows = 20;

        private readonly IUnitOfWork _unitOfWork;
        private readonly IWorkScheduleReader _reader;
        private readonly IWorkScheduleCalculator _calculator;

        public WorkOverlapGuard(IUnitOfWork unitOfWork, IWorkScheduleReader reader, IWorkScheduleCalculator calculator)
        {
            _unitOfWork = unitOfWork;
            _reader = reader;
            _calculator = calculator;
        }

        public async Task EnsureRuleFitsAsync(WorkScheduleRule candidate, string employeeName, IReadOnlyCollection<Guid> ignoreRuleIds,
            CancellationToken cancellationToken = default)
        {
            var ignored = ignoreRuleIds.Append(candidate.Id).ToHashSet();
            foreach (var (from, to) in await WindowsAsync(candidate, ignored, cancellationToken))
            {
                var mine = _calculator.Expand(new[] { candidate }, Array.Empty<WorkScheduleEntry>(), from, to).Where(o => !o.IsCancelled).ToList();
                if (mine.Count == 0) continue;
                var others = (await _reader.GetAsync(from.AddDays(-1), to.AddDays(1), UnitScope.All, candidate.EmployeeId, cancellationToken))
                    .Where(o => !o.IsCancelled && (o.RuleId == null || !ignored.Contains(o.RuleId.Value))).ToList();
                foreach (var session in mine)
                {
                    var clash = others.FirstOrDefault(o => o.Overlaps(session.StartUtc, session.EndUtc));
                    if (clash != null) throw new DuplicateNameException(string.Format(WorkScheduleMessages.OverlapsOwnShift, employeeName, clash.ShiftName, clash.WorkDate));
                }
            }
        }

        public async Task EnsureSessionFitsAsync(WorkOccurrence candidate, string employeeName, CancellationToken cancellationToken = default)
        {
            if (candidate.IsCancelled) return;
            var others = (await _reader.GetAsync(candidate.WorkDate.AddDays(-1), candidate.WorkDate.AddDays(1), UnitScope.All, candidate.EmployeeId, cancellationToken))
                .Where(o => !o.IsCancelled && o.SourceKey != candidate.SourceKey);
            var clash = others.FirstOrDefault(o => o.Overlaps(candidate.StartUtc, candidate.EndUtc));
            if (clash != null) throw new DuplicateNameException(string.Format(WorkScheduleMessages.OverlapsOwnShift, employeeName, clash.ShiftName, clash.WorkDate));
        }

        /// <summary>The periods to compare: the rule's first weeks, and where the person's other work starts after them.</summary>
        private async Task<List<(DateTime From, DateTime To)>> WindowsAsync(WorkScheduleRule rule, HashSet<Guid> ignored, CancellationToken cancellationToken)
        {
            var start = rule.EffectiveFrom.Date;
            var end = rule.EffectiveTo?.Date;
            var firstEnd = start.AddDays(FirstWindowDays - 1);
            if (end != null && end < firstEnd) firstEnd = end.Value;
            var windows = new List<(DateTime, DateTime)> { (start, firstEnd) };
            if (end != null && end <= firstEnd) return windows;

            var horizon = end ?? DateTime.MaxValue.Date;
            var laterStarts = await _unitOfWork.WorkScheduleRules.GetAll()
                .Where(r => r.IsActive && r.EmployeeId == rule.EmployeeId && r.EffectiveFrom > firstEnd && r.EffectiveFrom <= horizon)
                .Select(r => new { r.Id, r.EffectiveFrom }).ToListAsync(cancellationToken);
            var oneOffs = await _unitOfWork.WorkScheduleEntries.GetAll()
                .Where(e => e.IsActive && e.EmployeeId == rule.EmployeeId && e.WorkDate > firstEnd && e.WorkDate <= horizon)
                .Select(e => e.WorkDate).ToListAsync(cancellationToken);

            var extra = laterStarts.Where(r => !ignored.Contains(r.Id)).Select(r => r.EffectiveFrom.Date)
                .Concat(oneOffs.Select(d => d.Date)).Distinct().OrderBy(d => d).Take(MaxLaterWindows);
            foreach (var day in extra)
                windows.Add((day, end != null && end < day.AddDays(LaterWindowDays - 1) ? end.Value : day.AddDays(LaterWindowDays - 1)));
            return windows;
        }
    }
}
