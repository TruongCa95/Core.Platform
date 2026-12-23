namespace Modules.Organization.Application.Commands.ImportTeachers
{
    /// <param name="EmployeesCreated">New employee records.</param>
    /// <param name="AssignmentsCreated">New assignments (one per person and unit).</param>
    /// <param name="AlreadyLinked">People who already had a record (skipped, not changed).</param>
    /// <param name="WithoutUnit">Ids of people with no unit yet (their classes have none): to assign by hand.</param>
    /// <param name="NotInDirectory">Ids that are no user of the tenant any more (deleted logins): no record created.</param>
    public sealed record ImportTeachersResult(
        int EmployeesCreated, int AssignmentsCreated, int AlreadyLinked,
        IReadOnlyList<Guid> WithoutUnit, IReadOnlyList<Guid> NotInDirectory);
}
