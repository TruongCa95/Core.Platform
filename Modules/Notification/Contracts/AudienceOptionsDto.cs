using BuildingBlocks.Identity;

namespace Modules.Notification.Contracts
{
    /// <summary>Roles and users that can be picked as an announcement's audience.</summary>
    public sealed record AudienceOptionsDto(IReadOnlyList<DirectoryRole> Roles, IReadOnlyList<DirectoryUser> Users);
}
