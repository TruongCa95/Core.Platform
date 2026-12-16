using BuildingBlocks.Identity;

namespace Modules.Notification.Contracts
{
    public sealed record NotificationList(int UnreadCount, List<NotificationDto> Items);
}
