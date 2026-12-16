using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>A month as yyyy and 1-12.</summary>
    public sealed record PayrollMonth(int Year, int Month);
}
