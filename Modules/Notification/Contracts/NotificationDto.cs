using BuildingBlocks.Identity;

namespace Modules.Notification.Contracts
{
    public sealed record NotificationDto(Guid Id, string Type, string Title, string Message, int? Year, int? Month, Guid? TeacherId, bool IsRead, DateTime CreatedDate,
        string? TargetRoute = null, string? TargetQuery = null);
}
