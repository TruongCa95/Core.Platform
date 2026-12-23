using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Modules.Organization.Contracts;
using Modules.WorkSchedule.Application.Helpers;
using Modules.WorkSchedule.Application.Messages;
using Modules.WorkSchedule.Application.Services;

namespace Modules.WorkSchedule.Application.Commands.ChangeWorkOccurrence
{
    public sealed class ChangeWorkOccurrenceCommandHandler : IRequestHandler<ChangeWorkOccurrenceCommand, Unit>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWorkOccurrenceResolver _resolver;
        private readonly IWorkReferenceChecker _references;
        private readonly IWorkScheduleCalculator _calculator;
        private readonly IWorkOverlapGuard _overlap;
        private readonly IWorkChangeGuard _changes;
        private readonly IWorkScheduleLog _log;
        private readonly IEmployeeAssignmentSource _employees;

        public ChangeWorkOccurrenceCommandHandler(IUnitOfWork unitOfWork, IWorkOccurrenceResolver resolver, IWorkReferenceChecker references,
            IWorkScheduleCalculator calculator, IWorkOverlapGuard overlap, IWorkChangeGuard changes, IWorkScheduleLog log, IEmployeeAssignmentSource employees)
        {
            _unitOfWork = unitOfWork;
            _resolver = resolver;
            _references = references;
            _calculator = calculator;
            _overlap = overlap;
            _changes = changes;
            _log = log;
            _employees = employees;
        }

        public async Task<Unit> Handle(ChangeWorkOccurrenceCommand request, CancellationToken cancellationToken)
        {
            var resolved = await _resolver.ResolveAsync(request.SourceKey, request.Scope, cancellationToken);
            var current = resolved.Session;
            var name = (await _employees.GetEmployeesAsync(new[] { current.EmployeeId }, cancellationToken)).FirstOrDefault()?.FullName ?? string.Empty;
            var before = _log.Describe(current, name);

            // The hours the session will have.
            string shiftName = current.ShiftName;
            Guid? shiftId = current.WorkShiftId;
            var start = current.StartTime;
            var end = current.EndTime;
            var breakMinutes = request.BreakMinutes ?? current.BreakMinutes;
            var zone = current.TimeZoneId;
            if (request.WorkShiftId is { } newShift)
            {
                var shift = await _references.RequireUsableShiftAsync(newShift, current.OrgUnitId, current.WorkDate, cancellationToken);
                (shiftName, shiftId, start, end, breakMinutes, zone) = (shift.Name, shift.Id, shift.StartTime, shift.EndTime, shift.BreakMinutes, shift.TimeZoneId);
            }
            else
            {
                if (request.StartTime != null) { WorkClock.TryParse(request.StartTime, out start); }
                if (request.EndTime != null) { WorkClock.TryParse(request.EndTime, out end); }
            }
            var changedNote = request.Note != null && (string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim()) != current.Note;
            var sameHours = start == current.StartTime && end == current.EndTime && breakMinutes == current.BreakMinutes && shiftId == current.WorkShiftId;
            if (sameHours && !changedNote && !current.IsCancelled) return Unit.Value;   // nothing differs

            _calculator.Resolve(current.WorkDate, start, end, breakMinutes, zone, strict: true);
            var next = current with
            {
                ShiftName = shiftName, WorkShiftId = shiftId, StartTime = start, EndTime = end, BreakMinutes = breakMinutes, TimeZoneId = zone,
                Status = WorkEntryStatus.Planned, CancelReason = null,
                Note = request.Note != null ? (string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim()) : current.Note
            };
            var times = _calculator.Resolve(next.WorkDate, next.StartTime, next.EndTime, next.BreakMinutes, next.TimeZoneId);
            next = next with { StartUtc = times.StartUtc, EndUtc = times.EndUtc, PlannedMinutes = times.PlannedMinutes };

            await _changes.EnsureCanChangeAsync(new[] { current }, request.Reason, cancellationToken);
            await _overlap.EnsureSessionFitsAsync(next, name, cancellationToken);

            var entry = await _resolver.EditableEntryAsync(resolved, cancellationToken);
            entry.WorkShiftId = next.WorkShiftId;
            entry.ShiftName = next.ShiftName;
            entry.StartTime = next.StartTime;
            entry.EndTime = next.EndTime;
            entry.BreakMinutes = next.BreakMinutes;
            entry.TimeZoneId = next.TimeZoneId;
            entry.Status = WorkEntryStatus.Planned;
            entry.CancelReason = null;
            entry.Note = next.Note;
            entry.UpdatedDate = DateTime.UtcNow;

            await _log.AddAsync(WorkScheduleAction.OccurrenceChanged, entry.OrgUnitId, entry.EmployeeId, sourceKey: entry.SourceKey, ruleId: entry.RuleId,
                before: before, after: _log.Describe(next, name), reason: request.Reason, cancellationToken: cancellationToken);
            await _unitOfWork.CompleteAsync();
            return Unit.Value;
        }
    }
}
