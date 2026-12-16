using BuildingBlocks.Identity;

namespace Modules.Notification.Contracts
{
    /// <summary>Who an announcement goes to: "All", "Roles" (with role codes) or "Users" (with user ids).</summary>
    public sealed record AudienceDto(string Type, IReadOnlyList<string>? Roles, IReadOnlyList<Guid>? UserIds);
}
