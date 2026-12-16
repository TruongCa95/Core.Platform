

namespace Modules.Payroll.Contracts
{
    /// <param name="PayrollApproved">Gross pay already approved or paid (frozen).</param>
    /// <param name="PayrollPending">Gross pay not approved yet, computed live from the timesheets (an estimate).</param>
    public sealed record RevenueMonthDTO(
        int Month, decimal Revenue, decimal PayrollApproved, decimal PayrollPending, decimal PayrollCost, decimal Profit,
        IReadOnlyList<RevenueClassDTO> Classes);
}
