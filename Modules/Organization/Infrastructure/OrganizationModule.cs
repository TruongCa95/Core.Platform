using BuildingBlocks.Authorization.Enforcement;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Modules.Organization.Authorization;
using Modules.Organization.Application.Services;

namespace Modules.Organization.Infrastructure
{
    public static class OrganizationModule
    {
        public static IServiceCollection AddOrganizationModule(this IServiceCollection services)
        {
            services.AddAuthorizationCatalog<OrganizationAuthorizationCatalog>();
            services.AddValidatorsFromAssembly(typeof(OrganizationModule).Assembly);
            services.AddScoped<IEmployeeReader, EmployeeReader>();
            services.AddScoped<OrganizationAuditLog>();
            services.AddScoped<OrgUnitBranch>();
            // What other modules ask of Organization (the port is in Contracts).
            services.AddScoped<Modules.Organization.Contracts.IEmployeeAssignmentSource, EmployeeAssignmentSource>();
            return services;
        }
    }
}
