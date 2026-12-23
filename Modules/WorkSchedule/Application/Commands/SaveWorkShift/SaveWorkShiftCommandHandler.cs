using System.Data;
using BuildingBlocks.Helpers;
using BuildingBlocks.Models;
using Domain.Entities.WorkSchedule;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Contracts;
using Modules.WorkSchedule.Application.Helpers;
using Modules.WorkSchedule.Application.Messages;
using Modules.WorkSchedule.Application.Services;

namespace Modules.WorkSchedule.Application.Commands.SaveWorkShift
{
    public sealed class SaveWorkShiftCommandHandler : IRequestHandler<SaveWorkShiftCommand, Guid>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWorkScheduleCalculator _calculator;
        private readonly IWorkScheduleLog _log;
        private readonly IWorkRuleEditor _ruleEditor;
        private readonly IWorkOverlapGuard _overlap;
        private readonly IEmployeeAssignmentSource _employees;

        public SaveWorkShiftCommandHandler(IUnitOfWork unitOfWork, IWorkScheduleCalculator calculator, IWorkScheduleLog log, IWorkRuleEditor ruleEditor,
            IWorkOverlapGuard overlap, IEmployeeAssignmentSource employees)
        {
            _unitOfWork = unitOfWork;
            _calculator = calculator;
            _log = log;
            _ruleEditor = ruleEditor;
            _overlap = overlap;
            _employees = employees;
        }

        public async Task<Guid> Handle(SaveWorkShiftCommand request, CancellationToken cancellationToken)
        {
            // The unit of the shift must be in the caller's scope; a shift of no unit needs the tenant-wide permission.
            if (!request.Scope.Includes(request.OrgUnitId))
                throw new OperationNotAllowedException(request.OrgUnitId == null ? WorkScheduleMessages.ShiftAllUnitsNeedTenantScope : null);

            WorkClock.TryParse(request.StartTime, out var start);
            WorkClock.TryParse(request.EndTime, out var end);
            _calculator.Resolve(VietnamTime.Today, start, end, request.BreakMinutes, request.TimeZoneId);   // zone and break are valid

            var code = request.Code.Trim().ToUpperInvariant();
            WorkShift shift;
            string? before = null;
            if (request.Id is { } id)
            {
                shift = await _unitOfWork.WorkShifts.GetListByCondition(s => s.Id == id).FirstOrDefaultAsync(cancellationToken)
                        ?? throw new KeyNotFoundException(WorkScheduleMessages.ShiftNotFound);
                if (!request.Scope.Includes(shift.OrgUnitId)) throw new KeyNotFoundException(WorkScheduleMessages.ShiftNotFound);
                before = _log.Describe(shift);
            }
            else
            {
                shift = new WorkShift();
                await _unitOfWork.WorkShifts.AddAsync(shift);
            }
            if (await _unitOfWork.WorkShifts.GetAll().AnyAsync(s => s.Code == code && s.Id != shift.Id, cancellationToken))
                throw new DuplicateNameException(string.Format(WorkScheduleMessages.ShiftCodeExists, code));

            shift.Code = code;
            shift.Name = request.Name.Trim();
            shift.StartTime = start;
            shift.EndTime = end;
            shift.BreakMinutes = request.BreakMinutes;
            shift.TimeZoneId = request.TimeZoneId.Trim();
            shift.OrgUnitId = request.OrgUnitId;
            shift.ValidFrom = request.ValidFrom?.Date;
            shift.ValidTo = request.ValidTo?.Date;
            shift.IsActive = request.IsActive;
            shift.UpdatedDate = DateTime.UtcNow;

            await _log.AddAsync(request.Id == null ? WorkScheduleAction.ShiftCreated : WorkScheduleAction.ShiftUpdated, shift.OrgUnitId, null,
                shiftId: shift.Id, before: before, after: _log.Describe(shift), cancellationToken: cancellationToken);

            if (request.Id != null && request.ApplyToRulesFrom is { } from)
                await ApplyToRulesAsync(shift, from.Date, request.Scope, cancellationToken);

            await _unitOfWork.CompleteAsync();
            return shift.Id;
        }

        /// <summary>The active rules made from the shift take its new hours from <paramref name="from"/> on (each is ended and replaced).</summary>
        private async Task ApplyToRulesAsync(WorkShift shift, DateTime from, BuildingBlocks.Authorization.Enforcement.UnitScope scope, CancellationToken cancellationToken)
        {
            var rules = await _unitOfWork.WorkScheduleRules.GetListByCondition(r =>
                    r.IsActive && r.WorkShiftId == shift.Id && (r.EffectiveTo == null || r.EffectiveTo >= from))
                .ToListAsync(cancellationToken);
            var names = (await _employees.GetEmployeesAsync(rules.Select(r => r.EmployeeId).Distinct().ToList(), cancellationToken)).ToDictionary(e => e.Id, e => e.FullName);

            foreach (var rule in rules.Where(r => scope.Includes(r.OrgUnitId)))
            {
                var name = names.TryGetValue(rule.EmployeeId, out var n) ? n : string.Empty;
                var before = _log.Describe(rule, name);

                // The new hours must not collide with the person's other work.
                var candidate = _ruleEditor.Copy(rule);
                candidate.EffectiveFrom = from > rule.EffectiveFrom ? from : rule.EffectiveFrom;
                CopyHours(shift, candidate);
                await _overlap.EnsureRuleFitsAsync(candidate, name, new[] { rule.Id }, cancellationToken);

                var holder = await _ruleEditor.ReplaceFromAsync(rule, from, replacement => CopyHours(shift, replacement), cancellationToken);
                await _log.AddAsync(WorkScheduleAction.RuleReplaced, holder.OrgUnitId, holder.EmployeeId, ruleId: holder.Id, shiftId: shift.Id,
                    before: before, after: _log.Describe(holder, name), cancellationToken: cancellationToken);
            }
        }

        private static void CopyHours(WorkShift shift, WorkScheduleRule rule)
        {
            rule.ShiftName = shift.Name;
            rule.StartTime = shift.StartTime;
            rule.EndTime = shift.EndTime;
            rule.BreakMinutes = shift.BreakMinutes;
            rule.TimeZoneId = shift.TimeZoneId;
        }
    }
}
