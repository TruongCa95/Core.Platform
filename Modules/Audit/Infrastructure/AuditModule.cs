using BuildingBlocks.Audit;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Persistence;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Modules.Audit.Application.Services;
using Modules.Audit.Authorization;

namespace Modules.Audit.Infrastructure
{
    public static class AuditModule
    {
        public static IServiceCollection AddAuditModule(this IServiceCollection services)
        {
            services.AddAuthorizationCatalog<AuditAuthorizationCatalog>();
            services.AddValidatorsFromAssembly(typeof(AuditModule).Assembly);
            services.AddScoped<AuditNoticeQueue>();
            services.AddScoped<IAuditTrail, AuditTrail>();
            services.AddScoped<ICommitCheck, AuditNoticeFlush>();
            services.AddScoped<IAuditUnitFilter, AuditUnitFilter>();
            return services;
        }
    }
}
