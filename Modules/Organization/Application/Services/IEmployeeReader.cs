using BuildingBlocks.Authorization.Enforcement;
using Domain.Entities.Organization;
using Modules.Organization.Application.Queries.GetListEmployee;

namespace Modules.Organization.Application.Services
{
    /// <summary>Reads employees for the employee queries: who is visible in a unit scope, and the results with assignments.</summary>
    public interface IEmployeeReader
    {
        /// <summary>Employees visible in <paramref name="scope"/>: everyone for All, else those assigned (now or before) to a unit of it.</summary>
        IQueryable<Employee> Visible(UnitScope scope);

        /// <param name="assignmentScope">Decides <see cref="AssignmentResult.InScope"/> (where the caller may change assignments).</param>
        Task<List<EmployeeResult>> ToResultsAsync(IReadOnlyList<Employee> employees, UnitScope assignmentScope,
            CancellationToken cancellationToken = default);
    }
}
