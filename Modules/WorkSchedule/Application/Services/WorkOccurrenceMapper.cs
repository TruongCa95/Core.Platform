using Modules.Organization.Contracts;
using Modules.WorkSchedule.Application.Helpers;
using Modules.WorkSchedule.Application.Messages;
using Modules.WorkSchedule.Application.Queries.GetWorkSchedule;

namespace Modules.WorkSchedule.Application.Services
{
    /// <inheritdoc />
    public sealed class WorkOccurrenceMapper : IWorkOccurrenceMapper
    {
        private readonly IEmployeeAssignmentSource _employees;

        public WorkOccurrenceMapper(IEmployeeAssignmentSource employees) => _employees = employees;

        public async Task<IReadOnlyList<WorkOccurrenceResult>> ToResultsAsync(IReadOnlyList<WorkOccurrence> sessions, CancellationToken cancellationToken = default)
        {
            if (sessions.Count == 0) return Array.Empty<WorkOccurrenceResult>();
            var employeeIds = sessions.Select(s => s.EmployeeId).Concat(sessions.Where(s => s.SubstitutedFromEmployeeId.HasValue).Select(s => s.SubstitutedFromEmployeeId!.Value)).Distinct().ToList();
            var people = (await _employees.GetEmployeesAsync(employeeIds, cancellationToken)).ToDictionary(p => p.Id);
            var positions = (await _employees.GetPositionsAsync(sessions.Select(s => s.PositionId).Distinct().ToList(), cancellationToken)).ToDictionary(p => p.Id);
            var assignments = (await _employees.GetAssignmentsAsync(
                    sessions.Select(s => s.EmployeeId).Distinct().ToList(), sessions.Min(s => s.WorkDate), sessions.Max(s => s.WorkDate), cancellationToken))
                .ToLookup(a => a.EmployeeId);

            return sessions.Select(s =>
            {
                people.TryGetValue(s.EmployeeId, out var person);
                var warnings = new List<string>();
                if (!s.IsCancelled)
                {
                    if (person is { IsActive: false }) warnings.Add(WorkScheduleMessages.WarningEmployeeInactive);
                    if (!assignments[s.EmployeeId].Any(a => a.OrgUnitId == s.OrgUnitId && a.PositionId == s.PositionId && a.CoversDay(s.WorkDate)))
                        warnings.Add(WorkScheduleMessages.WarningNotAssigned);
                }
                var from = s.SubstitutedFromEmployeeId is { } fromId && people.TryGetValue(fromId, out var origin) ? origin : null;
                return new WorkOccurrenceResult(
                    s.SourceKey, s.RuleId, s.IsException, s.WorkDate, s.EmployeeId, person?.Code ?? string.Empty, person?.FullName ?? string.Empty,
                    s.SubstitutedFromEmployeeId, from?.FullName, s.WorkShiftId, s.ShiftName, WorkClock.Text(s.StartTime), WorkClock.Text(s.EndTime),
                    s.BreakMinutes, s.TimeZoneId, s.IsOvernight, s.OrgUnitId, s.PositionId,
                    positions.TryGetValue(s.PositionId, out var position) ? position.Name : string.Empty,
                    s.Status, s.CancelReason, s.Note, s.StartUtc, s.EndUtc, s.PlannedMinutes, warnings);
            }).ToList();
        }
    }
}
