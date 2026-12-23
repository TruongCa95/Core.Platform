using System.Data;
using BuildingBlocks.Helpers;
using BuildingBlocks.Models;
using Domain.Entities.WorkSchedule;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.WorkSchedule.Application.Commands.CreateWorkRule;
using Modules.WorkSchedule.Application.Messages;
using Modules.WorkSchedule.Application.Services;

namespace Modules.WorkSchedule.Application.Commands.UpdateWorkRule
{
    public sealed class UpdateWorkRuleCommandHandler : IRequestHandler<UpdateWorkRuleCommand, SaveWorkRuleResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWorkReferenceChecker _references;
        private readonly IWorkScheduleCalculator _calculator;
        private readonly IWorkOverlapGuard _overlap;
        private readonly IWorkChangeGuard _changes;
        private readonly IWorkRuleEditor _editor;
        private readonly IWorkScheduleLog _log;

        public UpdateWorkRuleCommandHandler(IUnitOfWork unitOfWork, IWorkReferenceChecker references, IWorkScheduleCalculator calculator,
            IWorkOverlapGuard overlap, IWorkChangeGuard changes, IWorkRuleEditor editor, IWorkScheduleLog log)
        {
            _unitOfWork = unitOfWork;
            _references = references;
            _calculator = calculator;
            _overlap = overlap;
            _changes = changes;
            _editor = editor;
            _log = log;
        }

        public async Task<SaveWorkRuleResult> Handle(UpdateWorkRuleCommand request, CancellationToken cancellationToken)
        {
            var rule = await _unitOfWork.WorkScheduleRules.GetListByCondition(r => r.Id == request.Id && r.IsActive).FirstOrDefaultAsync(cancellationToken)
                       ?? throw new KeyNotFoundException(WorkScheduleMessages.RuleNotFound);
            if (!request.Scope.Includes(rule.OrgUnitId)) throw new KeyNotFoundException(WorkScheduleMessages.RuleNotFound);   // not revealed
            if (!request.Scope.Includes(request.OrgUnitId)) throw new OperationNotAllowedException();
            if (rule.Version != request.Version) throw new DuplicateNameException(WorkScheduleMessages.RuleChangedByOther);

            var applyFrom = request.ApplyFrom.Date;
            if (rule.EffectiveTo is { } ended && ended.Date < applyFrom) throw new ArgumentException(string.Format(WorkScheduleMessages.RuleEnded, applyFrom));

            var employee = await _references.RequireEmployeeAsync(request.EmployeeId, cancellationToken);
            var position = await _references.RequirePositionAsync(request.PositionId, cancellationToken);
            var shiftChanged = rule.WorkShiftId != request.WorkShiftId;
            var shift = shiftChanged ? await _references.RequireUsableShiftAsync(request.WorkShiftId, request.OrgUnitId, applyFrom, cancellationToken) : null;
            var placeChanged = rule.EmployeeId != employee.Id || rule.OrgUnitId != request.OrgUnitId || rule.PositionId != position.Id;

            var name = employee.FullName;
            var before = _log.Describe(rule, name);
            Guid[] replaced = { rule.Id };

            // What the rule will be from the day on, checked before anything is staged.
            var candidate = _editor.Copy(rule);
            candidate.EffectiveFrom = applyFrom > rule.EffectiveFrom ? applyFrom : rule.EffectiveFrom;
            Apply(candidate, request, employee.Id, shift);
            var first = candidate.FirstSessionFrom(candidate.EffectiveFrom);
            if (first != null)
            {
                _calculator.Resolve(first.Value, candidate.StartTime, candidate.EndTime, candidate.BreakMinutes, candidate.TimeZoneId, strict: true);
                if (placeChanged) await _references.EnsureAssignedAsync(employee, position, candidate.OrgUnitId, first.Value, cancellationToken);
                await _overlap.EnsureRuleFitsAsync(candidate, name, replaced, cancellationToken);
            }
            if (applyFrom < VietnamTime.Today)
                await _changes.EnsureCanChangeRulePastAsync(rule.Id, applyFrom, request.Reason, cancellationToken);

            var holder = await _editor.ReplaceFromAsync(rule, applyFrom, target => Apply(target, request, employee.Id, shift), cancellationToken);
            await _log.AddAsync(WorkScheduleAction.RuleReplaced, holder.OrgUnitId, holder.EmployeeId, ruleId: holder.Id, before: before,
                after: _log.Describe(holder, name), reason: request.Reason, cancellationToken: cancellationToken);
            await _unitOfWork.CompleteAsync();

            return new SaveWorkRuleResult(holder.Id, holder.Version, first != null, first == null ? WorkScheduleMessages.RuleHasNoMatchingDay : null);
        }

        /// <summary>The requested values on a rule; the shift's hours are copied only when another shift was chosen.</summary>
        private static void Apply(WorkScheduleRule target, UpdateWorkRuleCommand request, Guid employeeId, WorkShift? shift)
        {
            target.EmployeeId = employeeId;
            target.OrgUnitId = request.OrgUnitId;
            target.PositionId = request.PositionId;
            target.DaysOfWeek = (WorkDays)request.DaysOfWeek;
            target.EffectiveTo = request.EffectiveTo?.Date;
            target.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
            if (shift == null) return;
            target.WorkShiftId = shift.Id;
            target.ShiftName = shift.Name;
            target.StartTime = shift.StartTime;
            target.EndTime = shift.EndTime;
            target.BreakMinutes = shift.BreakMinutes;
            target.TimeZoneId = shift.TimeZoneId;
        }
    }
}
