

namespace Modules.Payroll.Contracts
{
    public sealed record PayrollReportDTO(
        int Year, int Month, IReadOnlyList<PayrollReportRowDTO> Rows, decimal Gross, decimal Tax, decimal Net, int Pending, int Approved,
        int Paid);
}
