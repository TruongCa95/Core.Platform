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
            // What Organization asks of timesheets (the ports are in Organization.Contracts).
            services.AddScoped<Modules.Organization.Contracts.ITeachingHistorySource, TeachingHistorySource>();
            services.AddScoped<Modules.Organization.Contracts.ITimesheetUserSource, TimesheetUserSource>();
            // What the work schedule asks of timesheets (the port is in WorkSchedule.Contracts).
            services.AddScoped<Modules.WorkSchedule.Contracts.ITeachingScheduleSource, TeachingScheduleSource>();
            return services;
        }
    }
}
