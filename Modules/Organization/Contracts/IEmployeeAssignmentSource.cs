namespace Modules.Organization.Contracts
{
    /// <summary>
    /// Who works where, as other modules need it (the work schedule checks that a person is assigned to the unit and
    /// position it plans them for). Organization owns the tables and implements it; callers never read them.
    /// All lookups are limited to the signed-in tenant.
    /// </summary>
    public interface IEmployeeAssignmentSource
    {
        /// <summary>The employees among <paramref name="ids"/> that exist (inactive ones included).</summary>
        Task<IReadOnlyList<EmployeeSummary>> GetEmployeesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

        /// <summary>The employee whose login is <paramref name="userId"/>, or null.</summary>
        Task<EmployeeSummary?> FindByUserAsync(Guid userId, CancellationToken cancellationToken = default);

        /// <summary>The positions among <paramref name="ids"/> that exist (inactive ones included).</summary>
        Task<IReadOnlyList<PositionSummary>> GetPositionsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

        /// <summary>The active assignments of the given employees that share at least one day with [from, to].</summary>
        Task<IReadOnlyList<AssignmentSummary>> GetAssignmentsAsync(
            IReadOnlyCollection<Guid> employeeIds, DateTime from, DateTime to, CancellationToken cancellationToken = default);
    }
}
