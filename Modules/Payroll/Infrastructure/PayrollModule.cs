using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Modules.Payroll.Application.Services;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Infrastructure
{
    public static class PayrollModule
    {
        public static IServiceCollection AddPayrollModule(this IServiceCollection services)
        {
            services.AddScoped<ICalculationSalaryService, CalculationSalaryService>();
            services.AddValidatorsFromAssembly(typeof(PayrollModule).Assembly);
            return services;
        }
    }
}
