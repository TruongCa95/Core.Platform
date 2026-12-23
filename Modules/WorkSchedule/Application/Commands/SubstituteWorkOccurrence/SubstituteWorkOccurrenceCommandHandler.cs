using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Modules.WorkSchedule.Application.Messages;
using Modules.WorkSchedule.Application.Services;

namespace Modules.WorkSchedule.Application.Commands.SubstituteWorkOccurrence
{
    public sealed class SubstituteWorkOccurrenceCommandHandler : IRequestHandler<SubstituteWorkOccurrenceCommand, Unit>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWorkOccurrenceResolver _resolver;
        private readonly IWorkReferenceChecker _references;
        private readonly IWorkOverlapGuard _overlap;
        private readonly IWorkChangeGuard _changes;
        private readonly IWorkScheduleLog _log;
        private readonly Modules.Organization.Contracts.IEmployeeAssignmentSource _employees;

        public SubstituteWorkOccurrenceCommandHandler(IUnitOfWork unitOfWork, IWorkOccurrenceResolver resolver, IWorkReferenceChecker references,
            IWorkOverlapGuard overlap, IWorkChangeGuard changes, IWorkScheduleLog log, Modules.Organization.Contracts.IEmployeeAssignmentSource employees)
        {
            _unitOfWork = unitOfWork;
            _resolver = resolver;
            _references = references;
            _overlap = overlap;
            _changes = changes;
            _log = log;
            _employees = employees;
        }

        public async Task<Unit> Handle(SubstituteWorkOccurrenceCommand request, CancellationToken cancellationToken)
        {
            var resolved = await _resolver.ResolveAsync(request.SourceKey, request.Scope, cancellationToken);
            var current = resolved.Session;
            if (current.EmployeeId == request.EmployeeId) return Unit.Value;   // already theirs: nothing to do

            var substitute = await _references.RequireEmployeeAsync(request.EmployeeId, cancellationToken);
            var position = await _references.RequirePositionAsync(current.PositionId, cancellationToken);
            await _references.EnsureAssignedAsync(substitute, position, current.OrgUnitId, current.WorkDate, cancellationToken);

            var previous = (await _employees.GetEmployeesAsync(new[] { current.EmployeeId }, cancellationToken)).FirstOrDefault()?.FullName ?? string.Empty;
            var next = current with
            {
                EmployeeId = substitute.Id,
                // Handing a session back to the person it was made for ends the substitution; otherwise remember who it was meant for.
                SubstitutedFromEmployeeId = current.SubstitutedFromEmployeeId == substitute.Id ? null : current.SubstitutedFromEmployeeId ?? current.EmployeeId
            };

            await _changes.EnsureCanChangeAsync(new[] { current }, request.Reason, cancellationToken);
            await _overlap.EnsureSessionFitsAsync(next, substitute.FullName, cancellationToken);

            var entry = await _resolver.EditableEntryAsync(resolved, cancellationToken);
            entry.EmployeeId = next.EmployeeId;
            entry.SubstitutedFromEmployeeId = next.SubstitutedFromEmployeeId;
            entry.UpdatedDate = DateTime.UtcNow;

            await _log.AddAsync(WorkScheduleAction.OccurrenceSubstituted, entry.OrgUnitId, entry.EmployeeId, sourceKey: entry.SourceKey, ruleId: entry.RuleId,
                before: _log.Describe(current, previous), after: _log.Describe(next, substitute.FullName), reason: request.Reason, alsoNotifyEmployeeId: current.EmployeeId, cancellationToken: cancellationToken);
            await _unitOfWork.CompleteAsync();
            return Unit.Value;
        }
    }
}
