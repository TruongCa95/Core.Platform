using Modules.Student.Authorization;
using BuildingBlocks.Authorization.Enforcement;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Modules.Student.Application.Services;
using Modules.Student.Contracts;

namespace Modules.Student.Infrastructure
{
    public static class StudentModule
    {
        public static IServiceCollection AddStudentModule(this IServiceCollection services)
        {
            services.AddAuthorizationCatalog<StudentAuthorizationCatalog>();
            services.AddValidatorsFromAssembly(typeof(StudentModule).Assembly);
            services.AddScoped<IEnrolmentScope, EnrolmentScope>();
            // How other modules read students and enrolments.
            services.AddScoped<IStudentQueries, StudentQueries>();
            return services;
        }
    }
}
