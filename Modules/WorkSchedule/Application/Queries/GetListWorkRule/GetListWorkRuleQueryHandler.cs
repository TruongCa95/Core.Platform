using BuildingBlocks.Helpers;
using BuildingBlocks.Models;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Contracts;
using Modules.WorkSchedule.Application.Helpers;
using Modules.WorkSchedule.Application.Services;

namespace Modules.WorkSchedule.Application.Queries.GetListWorkRule
{
    public sealed class GetListWorkRuleQueryHandler : IRequestHandler<GetListWorkRuleQuery, PagedResult<WorkRuleResult>>
    {
        private const int MaxPageSize = 100;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWorkUnitFilter _units;
        private readonly IEmployeeAssignmentSource _employees;

        public GetListWorkRuleQueryHandler(IUnitOfWork unitOfWork, IWorkUnitFilter units, IEmployeeAssignmentSource employees)
        {
            _unitOfWork = unitOfWork;
            _units = units;
            _employees = employees;
        }

        public async Task<PagedResult<WorkRuleResult>> Handle(GetListWorkRuleQuery request, CancellationToken cancellationToken)
        {
            var page = Math.Max(1, request.Page);
            var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);
            var result = new PagedResult<WorkRuleResult> { Page = page, PageSize = pageSize };

            var scope = await _units.NarrowAsync(request.Scope, request.OrgUnitId, cancellationToken);
            if (scope.IsNone) return result;

            var query = _unitOfWork.WorkScheduleRules.GetAll().Where(r => r.IsActive);
            if (!scope.IsAll)
            {
                var units = scope.Units.ToList();
                query = query.Where(r => units.Contains(r.OrgUnitId));
            }
            if (request.EmployeeId is { } employee) query = query.Where(r => r.EmployeeId == employee);
            if (request.ActiveOn is { } day)
            {
                var date = day.Date;
                query = query.Where(r => r.EffectiveFrom <= date && (r.EffectiveTo == null || r.EffectiveTo >= date));
            }
            else if (!request.IncludeEnded)
            {
                var today = VietnamTime.Today;
                query = query.Where(r => r.EffectiveTo == null || r.EffectiveTo >= today);
            }

            result.TotalCount = await query.CountAsync(cancellationToken);
            result.TotalPages = (int)Math.Ceiling(result.TotalCount / (double)pageSize);
            var rules = await query.OrderByDescending(r => r.EffectiveFrom).ThenBy(r => r.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);

            var people = (await _employees.GetEmployeesAsync(rules.Select(r => r.EmployeeId).Distinct().ToList(), cancellationToken)).ToDictionary(e => e.Id);
            var positions = (await _employees.GetPositionsAsync(rules.Select(r => r.PositionId).Distinct().ToList(), cancellationToken)).ToDictionary(p => p.Id);
            result.Items = rules.Select(r =>
            {
                people.TryGetValue(r.EmployeeId, out var person);
                return new WorkRuleResult(r.Id, r.EmployeeId, person?.Code ?? string.Empty, person?.FullName ?? string.Empty, r.WorkShiftId, r.ShiftName,
                    WorkClock.Text(r.StartTime), WorkClock.Text(r.EndTime), r.BreakMinutes, r.TimeZoneId, r.OrgUnitId, r.PositionId,
                    positions.TryGetValue(r.PositionId, out var position) ? position.Name : string.Empty, (int)r.DaysOfWeek, r.EffectiveFrom, r.EffectiveTo, r.Note, r.Version);
            }).ToList();
            return result;
        }
    }
}
