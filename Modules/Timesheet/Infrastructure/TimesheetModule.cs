using Modules.Timesheet.Authorization;
using BuildingBlocks.Authorization.Enforcement;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Modules.Timesheet.Application.Services;

namespace Modules.Timesheet.Infrastructure
{
    public static class TimesheetModule
    {
        public static IServiceCollection AddTimesheetModule(this IServiceCollection services)
        {
            services.AddAuthorizationCatalog<TimesheetAuthorizationCatalog>();
            services.AddValidatorsFromAssembly(typeof(TimesheetModule).Assembly);
            services.AddScoped<ITimesheetLockGuard, TimesheetLockGuard>();
            // What Payroll asks of timesheets (the port is in Payroll.Contracts).
            services.AddScoped<Modules.Payroll.Contracts.IPayrollTimesheetSource, PayrollTimesheetSource>();
            return services;
        }
    }
}
