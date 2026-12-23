using System.Data;
using BuildingBlocks.Helpers;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Contracts;
using Modules.WorkSchedule.Application.Messages;
using Modules.WorkSchedule.Application.Services;

namespace Modules.WorkSchedule.Application.Commands.EndWorkRule
{
    /// <summary>Returns the rule's new version.</summary>
    public sealed class EndWorkRuleCommandHandler : IRequestHandler<EndWorkRuleCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWorkChangeGuard _changes;
        private readonly IWorkScheduleLog _log;
        private readonly IEmployeeAssignmentSource _employees;

        public EndWorkRuleCommandHandler(IUnitOfWork unitOfWork, IWorkChangeGuard changes, IWorkScheduleLog log, IEmployeeAssignmentSource employees)
        {
            _unitOfWork = unitOfWork;
            _changes = changes;
            _log = log;
            _employees = employees;
        }

        public async Task<int> Handle(EndWorkRuleCommand request, CancellationToken cancellationToken)
        {
            var rule = await _unitOfWork.WorkScheduleRules.GetListByCondition(r => r.Id == request.Id && r.IsActive).FirstOrDefaultAsync(cancellationToken)
                       ?? throw new KeyNotFoundException(WorkScheduleMessages.RuleNotFound);
            if (!request.Scope.Includes(rule.OrgUnitId)) throw new KeyNotFoundException(WorkScheduleMessages.RuleNotFound);
            if (rule.Version != request.Version) throw new DuplicateNameException(WorkScheduleMessages.RuleChangedByOther);

            var from = request.From.Date;
            if (rule.EffectiveTo is { } ended && ended.Date < from) throw new ArgumentException(string.Format(WorkScheduleMessages.RuleEnded, from));

            var name = (await _employees.GetEmployeesAsync(new[] { rule.EmployeeId }, cancellationToken)).FirstOrDefault()?.FullName ?? string.Empty;
            var before = _log.Describe(rule, name);
            if (from < VietnamTime.Today)
                await _changes.EnsureCanChangeRulePastAsync(rule.Id, from, request.Reason, cancellationToken);

            if (from <= rule.EffectiveFrom.Date) rule.IsActive = false;   // it never applied: nothing is left to show
            else rule.EffectiveTo = from.AddDays(-1);
            rule.Version++;
            rule.UpdatedDate = DateTime.UtcNow;

            await _log.AddAsync(WorkScheduleAction.RuleEnded, rule.OrgUnitId, rule.EmployeeId, ruleId: rule.Id, before: before,
                after: rule.IsActive ? _log.Describe(rule, name) : null, reason: request.Reason, cancellationToken: cancellationToken);
            await _unitOfWork.CompleteAsync();
            return rule.Version;
        }
    }
}
