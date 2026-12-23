using BuildingBlocks.Authorization.Enforcement;
using Domain.Entities.Organization;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Application.Queries.GetListEmployee;

namespace Modules.Organization.Application.Services
{
    /// <summary>Employees as results, with their assignments, in two queries (no N+1).</summary>
    public sealed class EmployeeReader : IEmployeeReader
    {
        private readonly IUnitOfWork _unitOfWork;

        public EmployeeReader(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public IQueryable<Employee> Visible(UnitScope scope)
        {
            var employees = _unitOfWork.Employees.GetAll();
            if (scope.IsAll) return employees;
            var centers = scope.Units.ToList();
            var assigned = _unitOfWork.EmployeeAssignments.GetAll()
                .Where(a => a.IsActive && centers.Contains(a.OrgUnitId))
                .Select(a => a.EmployeeId);
            return employees.Where(e => assigned.Contains(e.Id));
        }

        public async Task<List<EmployeeResult>> ToResultsAsync(IReadOnlyList<Employee> employees, UnitScope assignmentScope,
            CancellationToken cancellationToken = default)
        {
            var ids = employees.Select(e => e.Id).ToList();
            var assignments = await _unitOfWork.EmployeeAssignments.GetAll()
                .Where(a => a.IsActive && ids.Contains(a.EmployeeId))
                .Join(_unitOfWork.Positions.GetAll(), a => a.PositionId, p => p.Id, (a, p) => new { a, p })
                .OrderBy(x => x.a.EffectiveFrom)
                .ToListAsync(cancellationToken);
            var byEmployee = assignments.ToLookup(x => x.a.EmployeeId);
            return employees.Select(e => new EmployeeResult(
                e.Id, e.Code, e.FullName, e.UserId, e.Status, e.Note,
                byEmployee[e.Id].Select(x => new AssignmentResult(
                    x.a.Id, x.a.OrgUnitId, x.p.Id, x.p.Code, x.p.Name, x.p.IsTeaching, x.a.EffectiveFrom, x.a.EffectiveTo,
                    x.a.Note, assignmentScope.Includes(x.a.OrgUnitId))).ToList())).ToList();
        }
    }
}
