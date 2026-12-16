using BuildingBlocks.Identity;

namespace Modules.Notification.Contracts
{
    public sealed record AnnouncementDto(
        Guid Id, string Title, string Message, string AudienceType, IReadOnlyList<string> AudienceRoles, int AudienceUserCount,
        bool SendEmail, int RecipientCount, int ReadCount, string CreatedBy, DateTime CreatedDate);
}
