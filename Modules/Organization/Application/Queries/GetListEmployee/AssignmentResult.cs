namespace Modules.Organization.Application.Queries.GetListEmployee
{
    /// <param name="InScope">The caller may change it (its unit is in the caller's scope for assignments).</param>
    public sealed record AssignmentResult(
        Guid Id, Guid OrgUnitId, Guid PositionId, string PositionCode, string PositionName, bool IsTeaching,
        DateTime EffectiveFrom, DateTime? EffectiveTo, string? Note, bool InScope);
}
