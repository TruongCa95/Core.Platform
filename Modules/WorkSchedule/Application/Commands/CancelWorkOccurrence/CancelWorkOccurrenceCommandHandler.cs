using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Modules.Organization.Contracts;
using Modules.WorkSchedule.Application.Services;

namespace Modules.WorkSchedule.Application.Commands.CancelWorkOccurrence
{
    public sealed class CancelWorkOccurrenceCommandHandler : IRequestHandler<CancelWorkOccurrenceCommand, Unit>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWorkOccurrenceResolver _resolver;
        private readonly IWorkChangeGuard _changes;
        private readonly IWorkScheduleLog _log;
        private readonly IEmployeeAssignmentSource _employees;

        public CancelWorkOccurrenceCommandHandler(IUnitOfWork unitOfWork, IWorkOccurrenceResolver resolver, IWorkChangeGuard changes, IWorkScheduleLog log,
            IEmployeeAssignmentSource employees)
        {
            _unitOfWork = unitOfWork;
            _resolver = resolver;
            _changes = changes;
            _log = log;
            _employees = employees;
        }

        public async Task<Unit> Handle(CancelWorkOccurrenceCommand request, CancellationToken cancellationToken)
        {
            var resolved = await _resolver.ResolveAsync(request.SourceKey, request.Scope, cancellationToken);
            if (resolved.Session.IsCancelled) return Unit.Value;   // already done

            await _changes.EnsureCanChangeAsync(new[] { resolved.Session }, request.Reason, cancellationToken);
            var name = (await _employees.GetEmployeesAsync(new[] { resolved.Session.EmployeeId }, cancellationToken)).FirstOrDefault()?.FullName ?? string.Empty;
            var before = _log.Describe(resolved.Session, name);

            var entry = await _resolver.EditableEntryAsync(resolved, cancellationToken);
            entry.Status = WorkEntryStatus.Cancelled;
            entry.CancelReason = request.Reason.Trim();
            entry.UpdatedDate = DateTime.UtcNow;

            await _log.AddAsync(WorkScheduleAction.OccurrenceCancelled, entry.OrgUnitId, entry.EmployeeId, sourceKey: entry.SourceKey, ruleId: entry.RuleId,
                before: before, after: _log.Describe(resolved.Session with { Status = WorkEntryStatus.Cancelled }, name), reason: request.Reason, cancellationToken: cancellationToken);
            await _unitOfWork.CompleteAsync();
            return Unit.Value;
        }
    }
}
