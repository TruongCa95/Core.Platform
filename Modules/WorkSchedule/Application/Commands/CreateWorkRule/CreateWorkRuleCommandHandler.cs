using BuildingBlocks.Helpers;
using BuildingBlocks.Models;
using Domain.Entities.WorkSchedule;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Modules.WorkSchedule.Application.Messages;
using Modules.WorkSchedule.Application.Services;

namespace Modules.WorkSchedule.Application.Commands.CreateWorkRule
{
    public sealed class CreateWorkRuleCommandHandler : IRequestHandler<CreateWorkRuleCommand, SaveWorkRuleResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWorkReferenceChecker _references;
        private readonly IWorkScheduleCalculator _calculator;
        private readonly IWorkOverlapGuard _overlap;
        private readonly IWorkChangeGuard _changes;
        private readonly IWorkScheduleLog _log;

        public CreateWorkRuleCommandHandler(IUnitOfWork unitOfWork, IWorkReferenceChecker references, IWorkScheduleCalculator calculator,
            IWorkOverlapGuard overlap, IWorkChangeGuard changes, IWorkScheduleLog log)
        {
            _unitOfWork = unitOfWork;
            _references = references;
            _calculator = calculator;
            _overlap = overlap;
            _changes = changes;
            _log = log;
        }

        public async Task<SaveWorkRuleResult> Handle(CreateWorkRuleCommand request, CancellationToken cancellationToken)
        {
            if (!request.Scope.Includes(request.OrgUnitId)) throw new OperationNotAllowedException();

            var from = request.EffectiveFrom.Date;
            var employee = await _references.RequireEmployeeAsync(request.EmployeeId, cancellationToken);
            var position = await _references.RequirePositionAsync(request.PositionId, cancellationToken);
            var shift = await _references.RequireUsableShiftAsync(request.WorkShiftId, request.OrgUnitId, from, cancellationToken);

            var rule = new WorkScheduleRule
            {
                EmployeeId = employee.Id, WorkShiftId = shift.Id, ShiftName = shift.Name, StartTime = shift.StartTime, EndTime = shift.EndTime,
                BreakMinutes = shift.BreakMinutes, TimeZoneId = shift.TimeZoneId, OrgUnitId = request.OrgUnitId, PositionId = position.Id,
                DaysOfWeek = (WorkDays)request.DaysOfWeek, EffectiveFrom = from, EffectiveTo = request.EffectiveTo?.Date,
                Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim()
            };

            var firstDay = rule.FirstSessionFrom(from);
            if (firstDay != null)
            {
                _calculator.Resolve(firstDay.Value, rule.StartTime, rule.EndTime, rule.BreakMinutes, rule.TimeZoneId, strict: true);
                await _references.EnsureAssignedAsync(employee, position, rule.OrgUnitId, firstDay.Value, cancellationToken);

                if (from < VietnamTime.Today)
                {
                    var pastEnd = new[] { VietnamTime.Today.AddDays(-1), rule.EffectiveTo ?? DateTime.MaxValue.Date, from.AddDays(_calculator.MaxRangeDays - 1) }.Min();
                    await _changes.EnsureCanChangeAsync(_calculator.Expand(new[] { rule }, Array.Empty<WorkScheduleEntry>(), from, pastEnd), request.Reason, cancellationToken);
                }
                await _overlap.EnsureRuleFitsAsync(rule, employee.FullName, Array.Empty<Guid>(), cancellationToken);
            }

            await _unitOfWork.WorkScheduleRules.AddAsync(rule);
            await _log.AddAsync(WorkScheduleAction.RuleCreated, rule.OrgUnitId, rule.EmployeeId, ruleId: rule.Id, after: _log.Describe(rule, employee.FullName),
                reason: request.Reason, cancellationToken: cancellationToken);
            await _unitOfWork.CompleteAsync();

            return new SaveWorkRuleResult(rule.Id, rule.Version, firstDay != null, firstDay == null ? WorkScheduleMessages.RuleHasNoMatchingDay : null);
        }
    }
}
