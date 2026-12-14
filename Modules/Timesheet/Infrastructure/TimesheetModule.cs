using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Modules.Timesheet.Application.Services;

namespace Modules.Timesheet.Infrastructure
{
    public static class TimesheetModule
    {
        public static IServiceCollection AddTimesheetModule(this IServiceCollection services)
        {
            services.AddValidatorsFromAssembly(typeof(TimesheetModule).Assembly);
            services.AddScoped<ITimesheetLockGuard, TimesheetLockGuard>();
            services.AddScoped<ITimesheetClosingService, TimesheetClosingService>();
            return services;
        }
    }
}
