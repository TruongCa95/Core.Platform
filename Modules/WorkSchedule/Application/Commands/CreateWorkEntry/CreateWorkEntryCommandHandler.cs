using BuildingBlocks.Models;
using Domain.Entities.WorkSchedule;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Modules.WorkSchedule.Application.Helpers;
using Modules.WorkSchedule.Application.Messages;
using Modules.WorkSchedule.Application.Services;

namespace Modules.WorkSchedule.Application.Commands.CreateWorkEntry
{
    /// <summary>Returns the session's <c>SourceKey</c>.</summary>
    public sealed class CreateWorkEntryCommandHandler : IRequestHandler<CreateWorkEntryCommand, string>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWorkReferenceChecker _references;
        private readonly IWorkScheduleCalculator _calculator;
        private readonly IWorkOverlapGuard _overlap;
        private readonly IWorkChangeGuard _changes;
        private readonly IWorkScheduleLog _log;

        public CreateWorkEntryCommandHandler(IUnitOfWork unitOfWork, IWorkReferenceChecker references, IWorkScheduleCalculator calculator,
            IWorkOverlapGuard overlap, IWorkChangeGuard changes, IWorkScheduleLog log)
        {
            _unitOfWork = unitOfWork;
            _references = references;
            _calculator = calculator;
            _overlap = overlap;
            _changes = changes;
            _log = log;
        }

        public async Task<string> Handle(CreateWorkEntryCommand request, CancellationToken cancellationToken)
        {
            if (!request.Scope.Includes(request.OrgUnitId)) throw new OperationNotAllowedException();

            var day = request.WorkDate.Date;
            var employee = await _references.RequireEmployeeAsync(request.EmployeeId, cancellationToken);
            var position = await _references.RequirePositionAsync(request.PositionId, cancellationToken);

            var entry = new WorkScheduleEntry
            {
                Origin = WorkEntryOrigin.Manual, WorkDate = day, EmployeeId = employee.Id, OrgUnitId = request.OrgUnitId, PositionId = position.Id,
                Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim()
            };
            if (request.WorkShiftId is { } shiftId)
            {
                var shift = await _references.RequireUsableShiftAsync(shiftId, request.OrgUnitId, day, cancellationToken);
                entry.WorkShiftId = shift.Id;
                entry.ShiftName = shift.Name;
                entry.StartTime = shift.StartTime;
                entry.EndTime = shift.EndTime;
                entry.BreakMinutes = shift.BreakMinutes;
                entry.TimeZoneId = shift.TimeZoneId;
            }
            else
            {
                if (!WorkClock.TryParse(request.StartTime, out var start) || !WorkClock.TryParse(request.EndTime, out var end))
                    throw new ArgumentException(WorkScheduleMessages.CustomHoursRequired);
                entry.ShiftName = request.ShiftName!.Trim();
                entry.StartTime = start;
                entry.EndTime = end;
                entry.BreakMinutes = request.BreakMinutes;
                entry.TimeZoneId = request.TimeZoneId!.Trim();
            }
            entry.SourceKey = _calculator.ManualKey(entry.Id);

            _calculator.Resolve(day, entry.StartTime, entry.EndTime, entry.BreakMinutes, entry.TimeZoneId, strict: true);
            await _references.EnsureAssignedAsync(employee, position, entry.OrgUnitId, day, cancellationToken);
            var session = _calculator.ToOccurrence(entry);
            await _changes.EnsureCanChangeAsync(new[] { session }, request.Reason, cancellationToken);
            await _overlap.EnsureSessionFitsAsync(session, employee.FullName, cancellationToken);

            await _unitOfWork.WorkScheduleEntries.AddAsync(entry);
            await _log.AddAsync(WorkScheduleAction.EntryCreated, entry.OrgUnitId, entry.EmployeeId, sourceKey: entry.SourceKey,
                after: _log.Describe(session, employee.FullName), reason: request.Reason, cancellationToken: cancellationToken);
            await _unitOfWork.CompleteAsync();
            return entry.SourceKey;
        }
    }
}
