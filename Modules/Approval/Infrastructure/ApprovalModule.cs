using BuildingBlocks.Authorization.Enforcement;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Modules.Approval.Application.Services;
using Modules.Approval.Authorization;
using Modules.Approval.Contracts;

namespace Modules.Approval.Infrastructure
{
    public static class ApprovalModule
    {
        /// <summary>
        /// Registers the approval engine. A module that owns a process adds its <see cref="IApprovalProcess"/> and
        /// <see cref="IApprovalBusinessAdapter"/> in its own Add...Module(); with none registered nothing can be enabled.
        /// </summary>
        public static IServiceCollection AddApprovalModule(this IServiceCollection services)
        {
            services.AddAuthorizationCatalog<ApprovalAuthorizationCatalog>();
            services.AddValidatorsFromAssembly(typeof(ApprovalModule).Assembly);
            services.AddScoped<ApprovalProcessRegistry>();
            services.AddScoped<IOrganizationalResolver, NearestUnitHoldersResolver>();
            services.AddScoped<IApprovalEligibility, ApprovalEligibility>();
            services.AddScoped<IApproverResolver, ApproverResolver>();
            services.AddScoped<IApprovalModeResolver, ApprovalModeResolver>();
            services.AddScoped<IApprovalBindingSelector, ApprovalBindingSelector>();
            services.AddScoped<IApprovalAuditLog, ApprovalAuditLog>();
            services.AddScoped<IApprovalNotifier, ApprovalNotifier>();
            services.AddScoped<IApprovalTaskFactory, ApprovalTaskFactory>();
            services.AddScoped<IApprovalRuntime, ApprovalRuntime>();
            services.AddScoped<IApprovalShadowRecorder, ApprovalShadowRecorder>();
            services.AddScoped<IApprovalRequests, ApprovalRequests>();
            services.AddScoped<IApprovalSimulator, ApprovalSimulator>();
            services.AddScoped<IApprovalPublishValidator, ApprovalPublishValidator>();
            return services;
        }
    }
}
