using BuildingBlocks.Notifications;
using Microsoft.Extensions.DependencyInjection;
using Modules.Notification.Application;

namespace Modules.Notification.Infrastructure
{
    public static class NotificationModule
    {
        public static IServiceCollection AddNotificationModule(this IServiceCollection services)
        {
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<IAnnouncementService, AnnouncementService>();
            return services;
        }
    }
}
