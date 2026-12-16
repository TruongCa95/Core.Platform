using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Notifications;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Modules.Notification.Application.Services;
using Modules.Notification.Authorization;

namespace Modules.Notification.Infrastructure
{
    public static class NotificationModule
    {
        public static IServiceCollection AddNotificationModule(this IServiceCollection services)
        {
            services.AddAuthorizationCatalog<NotificationAuthorizationCatalog>();
            // Delivering a notification is used by the other modules, so it stays a service; the module's own
            // endpoints go through commands and queries.
            services.AddScoped<INotificationService, NotificationService>();
            services.AddValidatorsFromAssembly(typeof(NotificationModule).Assembly);
            return services;
        }
    }
}
