using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Contracts;

namespace Modules.Organization.Application.Services
{
    /// <summary>Answers other modules' questions about employees, positions and assignments (the port is in Contracts).</summary>
    public sealed class EmployeeAssignmentSource : IEmployeeAssignmentSource
    {
        private readonly IUnitOfWork _unitOfWork;

        public EmployeeAssignmentSource(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<IReadOnlyList<EmployeeSummary>> GetEmployeesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
        {
            if (ids.Count == 0) return Array.Empty<EmployeeSummary>();
            var list = ids.Distinct().ToList();
            return await _unitOfWork.Employees.GetAll()
                .Where(e => list.Contains(e.Id))
                .Select(e => new EmployeeSummary(e.Id, e.Code, e.FullName, e.UserId, e.IsActive && e.Status == EmployeeStatus.Active))
                .ToListAsync(cancellationToken);
        }

        public async Task<EmployeeSummary?> FindByUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
            await _unitOfWork.Employees.GetAll()
                .Where(e => e.UserId == userId)
                .Select(e => new EmployeeSummary(e.Id, e.Code, e.FullName, e.UserId, e.IsActive && e.Status == EmployeeStatus.Active))
                .FirstOrDefaultAsync(cancellationToken);

        public async Task<IReadOnlyList<PositionSummary>> GetPositionsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
        {
            if (ids.Count == 0) return Array.Empty<PositionSummary>();
            var list = ids.Distinct().ToList();
            return await _unitOfWork.Positions.GetAll()
                .Where(p => list.Contains(p.Id))
                .Select(p => new PositionSummary(p.Id, p.Code, p.Name, p.IsActive, p.IsTeaching))
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<AssignmentSummary>> GetAssignmentsAsync(
            IReadOnlyCollection<Guid> employeeIds, DateTime from, DateTime to, CancellationToken cancellationToken = default)
        {
            if (employeeIds.Count == 0) return Array.Empty<AssignmentSummary>();
            var list = employeeIds.Distinct().ToList();
            var first = from.Date;
            var last = to.Date;
            return await _unitOfWork.EmployeeAssignments.GetAll()
                .Where(a => a.IsActive && list.Contains(a.EmployeeId) && a.EffectiveFrom <= last && (a.EffectiveTo == null || a.EffectiveTo >= first))
                .Select(a => new AssignmentSummary(a.EmployeeId, a.OrgUnitId, a.PositionId, a.EffectiveFrom, a.EffectiveTo))
                .ToListAsync(cancellationToken);
        }
    }
}
