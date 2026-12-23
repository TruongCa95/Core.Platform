using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Entities.WorkSchedule;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Contracts;
using Modules.WorkSchedule.Application.Messages;

namespace Modules.WorkSchedule.Application.Services
{
    /// <inheritdoc />
    public sealed class WorkReferenceChecker : IWorkReferenceChecker
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmployeeAssignmentSource _employees;
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;

        public WorkReferenceChecker(IUnitOfWork unitOfWork, IEmployeeAssignmentSource employees, IUserDirectory directory, ITenantContext tenant)
        {
            _unitOfWork = unitOfWork;
            _employees = employees;
            _directory = directory;
            _tenant = tenant;
        }

        public async Task<EmployeeSummary> RequireEmployeeAsync(Guid employeeId, CancellationToken cancellationToken = default)
        {
            var employee = (await _employees.GetEmployeesAsync(new[] { employeeId }, cancellationToken)).FirstOrDefault()
                           ?? throw new KeyNotFoundException(WorkScheduleMessages.EmployeeNotFound);
            if (!employee.IsActive) throw new ArgumentException(string.Format(WorkScheduleMessages.EmployeeInactive, employee.FullName));
            return employee;
        }

        public async Task<PositionSummary> RequirePositionAsync(Guid positionId, CancellationToken cancellationToken = default)
        {
            var position = (await _employees.GetPositionsAsync(new[] { positionId }, cancellationToken)).FirstOrDefault()
                           ?? throw new KeyNotFoundException(WorkScheduleMessages.PositionNotFound);
            if (!position.IsActive) throw new ArgumentException(string.Format(WorkScheduleMessages.PositionInactive, position.Name));
            return position;
        }

        public async Task<WorkShift> RequireUsableShiftAsync(Guid shiftId, Guid orgUnitId, DateTime day, CancellationToken cancellationToken = default)
        {
            var shift = await _unitOfWork.WorkShifts.GetAll().FirstOrDefaultAsync(s => s.Id == shiftId, cancellationToken)
                        ?? throw new KeyNotFoundException(WorkScheduleMessages.ShiftNotFound);
            if (!shift.IsUsableOn(day)) throw new ArgumentException(string.Format(WorkScheduleMessages.ShiftInactive, shift.Name, day));
            if (shift.OrgUnitId is { } shiftUnit && shiftUnit != orgUnitId && !await IsBelowAsync(orgUnitId, shiftUnit, cancellationToken))
                throw new ArgumentException(string.Format(WorkScheduleMessages.ShiftOutOfUnit, shift.Name));
            return shift;
        }

        public async Task EnsureAssignedAsync(EmployeeSummary employee, PositionSummary position, Guid orgUnitId, DateTime day,
            CancellationToken cancellationToken = default)
        {
            var assignments = await _employees.GetAssignmentsAsync(new[] { employee.Id }, day, day, cancellationToken);
            if (!assignments.Any(a => a.OrgUnitId == orgUnitId && a.PositionId == position.Id && a.CoversDay(day)))
                throw new ArgumentException(string.Format(WorkScheduleMessages.NotAssigned, employee.FullName, position.Name, day));
        }

        /// <summary>Whether <paramref name="unitId"/> is <paramref name="ancestorId"/> or one of the units below it.</summary>
        private async Task<bool> IsBelowAsync(Guid unitId, Guid ancestorId, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(_tenant.TenantId)) return false;
            var units = (await _directory.GetOrgUnitsAsync(_tenant.TenantId, cancellationToken)).ToDictionary(u => u.Id);
            var seen = new HashSet<Guid>();
            for (Guid? current = unitId; current is { } id && seen.Add(id); current = units.TryGetValue(id, out var unit) ? unit.ParentId : null)
                if (id == ancestorId) return true;
            return false;
        }
    }
}
