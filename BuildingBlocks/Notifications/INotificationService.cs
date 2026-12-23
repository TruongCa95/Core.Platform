using BuildingBlocks.Identity;

namespace BuildingBlocks.Notifications
{
    public sealed record NotificationMessage(
        string Type, string Title, string Message, int? Year = null, int? Month = null, Guid? TeacherId = null,
        Guid? AnnouncementId = null, bool SendEmail = true, bool IsHtml = false,
        string? TargetRoute = null, string? TargetQuery = null);

    /// <summary>Delivers a notification in the app (stored for the bell) and by email (best effort).</summary>
    public interface INotificationService
    {
        Task NotifyAsync(IEnumerable<DirectoryUser> recipients, NotificationMessage message, CancellationToken cancellationToken = default);
    }

    /// <summary>Sends one email (plain text, or HTML when <c>isHtml</c> is set). Implementations must not throw for delivery problems; an unconfigured sender does nothing.</summary>
    public interface IEmailSender
    {
        Task SendAsync(string to, string subject, string body, bool isHtml = false, CancellationToken cancellationToken = default);
    }
}
