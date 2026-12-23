using Domain.Entities.WorkSchedule;
using Modules.Organization.Contracts;

namespace Modules.WorkSchedule.Application.Services
{
    /// <summary>
    /// Checks what a schedule names before it is saved: the employee, position and shift exist in the tenant and are
    /// usable, and the person is assigned to that position at that unit on the day. Other modules' data is reached
    /// only through their contracts.
    /// </summary>
    public interface IWorkReferenceChecker
    {
        /// <exception cref="KeyNotFoundException">No such employee (404).</exception>
        /// <exception cref="ArgumentException">The employee has left (400).</exception>
        Task<EmployeeSummary> RequireEmployeeAsync(Guid employeeId, CancellationToken cancellationToken = default);

        Task<PositionSummary> RequirePositionAsync(Guid positionId, CancellationToken cancellationToken = default);

        /// <summary>The shift, when it can be used on <paramref name="day"/> at <paramref name="orgUnitId"/> (its own unit or below).</summary>
        Task<WorkShift> RequireUsableShiftAsync(Guid shiftId, Guid orgUnitId, DateTime day, CancellationToken cancellationToken = default);

        /// <summary>Refuses (400) a day on which the employee has no assignment to that position at that unit.</summary>
        Task EnsureAssignedAsync(EmployeeSummary employee, PositionSummary position, Guid orgUnitId, DateTime day, CancellationToken cancellationToken = default);
    }
}
