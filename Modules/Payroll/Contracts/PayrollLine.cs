using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>A teacher's pay for one class in a month.</summary>
    /// <param name="BaseSalary">Session rates summed, before KPI.</param>
    /// <param name="Gross">Base salary × KPI factor plus allowances.</param>
    public sealed record PayrollLine(
        Guid ClassroomId, string ClassCode, int Sessions, decimal BaseSalary, decimal KpiFactor, decimal Allowance, decimal Gross);
}
