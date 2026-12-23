namespace Modules.Organization.Application.Queries.GetListPosition
{
    public sealed record PositionResult(Guid Id, string Code, string Name, bool IsTeaching, int DisplayOrder, bool IsActive);
}
