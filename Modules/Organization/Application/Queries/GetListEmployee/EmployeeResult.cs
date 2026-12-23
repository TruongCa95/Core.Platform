using Domain.Enums;

namespace Modules.Organization.Application.Queries.GetListEmployee
{
    public sealed record EmployeeResult(
        Guid Id, string Code, string FullName, Guid? UserId, EmployeeStatus Status, string? Note,
        IReadOnlyList<AssignmentResult> Assignments);
}
