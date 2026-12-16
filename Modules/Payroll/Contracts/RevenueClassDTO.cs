

namespace Modules.Payroll.Contracts
{
    /// <summary>One class's revenue against what its teaching cost (gross pay) in the month; no class = not tied to a class.</summary>
    public sealed record RevenueClassDTO(Guid? ClassroomId, string ClassCode, string ClassName, decimal Revenue, decimal PayrollCost);
}
