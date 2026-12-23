namespace Modules.Organization.Contracts
{
    /// <summary>One dated assignment of an employee to a position in a unit (dates in Vietnam time, both ends included).</summary>
    /// <param name="To">The last day, or null while it lasts.</param>
    public sealed record AssignmentSummary(Guid EmployeeId, Guid OrgUnitId, Guid PositionId, DateTime From, DateTime? To)
    {
        /// <summary>Whether the assignment holds on <paramref name="day"/>.</summary>
        public bool CoversDay(DateTime day) => From.Date <= day.Date && (To == null || To.Value.Date >= day.Date);
    }
}
