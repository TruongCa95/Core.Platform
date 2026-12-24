using Modules.Payroll.Authorization;
using BuildingBlocks.Authorization.Enforcement;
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
            services.AddAuthorizationCatalog<PayrollAuthorizationCatalog>();
            services.AddScoped<ICalculationSalaryService, CalculationSalaryService>();
            services.AddScoped<ITaxService, TaxService>();
            services.AddScoped<IMonthlyPayrollCalculator, MonthlyPayrollCalculator>();
            // What other modules may ask of Payroll.
            services.AddScoped<PayrollAuditLog>();
            services.AddScoped<PayrollRates>();
            services.AddScoped<IPayrollRates>(sp => sp.GetRequiredService<PayrollRates>());
            services.AddScoped<IPayrollPaymentQueries>(sp => sp.GetRequiredService<PayrollRates>());
            services.AddValidatorsFromAssembly(typeof(PayrollModule).Assembly);
            return services;
        }
    }
}
