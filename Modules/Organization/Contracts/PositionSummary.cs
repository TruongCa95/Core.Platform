namespace Modules.Organization.Contracts
{
    /// <summary>A job position as other modules see it.</summary>
    public sealed record PositionSummary(Guid Id, string Code, string Name, bool IsActive, bool IsTeaching);
}
