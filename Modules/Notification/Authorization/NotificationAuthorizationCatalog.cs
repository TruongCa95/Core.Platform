using BuildingBlocks.Authorization.Catalog;

namespace Modules.Notification.Authorization;

/// <summary>Permissions of the Notification module (announcements and inbox).</summary>
public sealed class NotificationAuthorizationCatalog : ModuleCatalog
{
    public const string ModuleCode = "NOTIFICATION";
    public const string ModuleName = "Notifications and announcements";

    [Permission("Open the Notification module.")]
    public const string Access = ModuleCode + Separator + AccessAction;

    [Permission("View the announcement history and audience options.")]
    public const string AnnouncementView = ModuleCode + Separator + "ANNOUNCEMENT_VIEW";

    [Permission("Send an announcement.")]
    public const string AnnouncementSend = ModuleCode + Separator + "ANNOUNCEMENT_SEND";

    [Permission("Recall a sent announcement.")]
    public const string AnnouncementRecall = ModuleCode + Separator + "ANNOUNCEMENT_RECALL";

    public NotificationAuthorizationCatalog() : base(ModuleCode, ModuleName) { }
}
