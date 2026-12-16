

namespace Modules.Payroll.Contracts
{
    public sealed record RevenueReportDTO(
        int Year, IReadOnlyList<RevenueMonthDTO> Months, decimal Revenue, decimal PayrollCost, decimal PayrollPending, decimal Profit);
}
