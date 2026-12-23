using Modules.Classroom.Authorization;
using BuildingBlocks.Authorization.Enforcement;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Modules.Classroom.Application.Services;
using Modules.Classroom.Contracts;

namespace Modules.Classroom.Infrastructure
{
    public static class ClassroomModule
    {
        public static IServiceCollection AddClassroomModule(this IServiceCollection services)
        {
            services.AddAuthorizationCatalog<ClassroomAuthorizationCatalog>();
            services.AddValidatorsFromAssembly(typeof(ClassroomModule).Assembly);
            // How other modules read classes.
            services.AddScoped<IClassroomQueries, ClassroomQueries>();
            services.AddScoped<IClassUnitScope, ClassUnitScope>();
            return services;
        }
    }
}
