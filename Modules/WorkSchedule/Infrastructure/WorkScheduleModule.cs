using BuildingBlocks.Authorization.Enforcement;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Modules.WorkSchedule.Application.Services;
using Modules.WorkSchedule.Authorization;
using Modules.WorkSchedule.Contracts;

namespace Modules.WorkSchedule.Infrastructure
{
    public static class WorkScheduleModule
    {
        public static IServiceCollection AddWorkScheduleModule(this IServiceCollection services)
        {
            services.AddAuthorizationCatalog<WorkScheduleAuthorizationCatalog>();
            services.AddValidatorsFromAssembly(typeof(WorkScheduleModule).Assembly);
            // Phase 3 replaces this with the answer from attendance.
            services.AddScoped<IWorkAttendanceLock, NeverLockedWorkAttendance>();
            services.AddSingleton<IWorkScheduleCalculator, WorkScheduleCalculator>();
            services.AddScoped<IWorkReferenceChecker, WorkReferenceChecker>();
            services.AddScoped<IWorkScheduleReader, WorkScheduleReader>();
            services.AddScoped<IWorkOverlapGuard, WorkOverlapGuard>();
            services.AddScoped<IWorkChangeGuard, WorkChangeGuard>();
            services.AddScoped<IWorkScheduleLog, WorkScheduleLog>();
            services.AddScoped<IWorkOccurrenceResolver, WorkOccurrenceResolver>();
            services.AddScoped<IWorkConflictFinder, WorkConflictFinder>();
            services.AddScoped<IWorkOccurrenceMapper, WorkOccurrenceMapper>();
            services.AddScoped<IWorkUnitFilter, WorkUnitFilter>();
            services.AddScoped<IWorkRuleEditor, WorkRuleEditor>();
            return services;
        }
    }
}
