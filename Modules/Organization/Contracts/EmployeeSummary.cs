namespace Modules.Organization.Contracts
{
    /// <summary>An employee as other modules see it.</summary>
    /// <param name="UserId">The employee's login (a teacher id of the timesheet module), or null without a login.</param>
    /// <param name="IsActive">Still working (status Active); false once the person has left.</param>
    public sealed record EmployeeSummary(Guid Id, string Code, string FullName, Guid? UserId, bool IsActive);
}
