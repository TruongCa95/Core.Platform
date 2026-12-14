using Domain.Enums;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Contracts
{
    public interface ICalculationSalaryService
    {
        List<CalculationSalaryResponse> CalculationSalary(List<CalculationSalaryRequest> requests);
        decimal CalculateKi(KiEnums ki);
    }
}
