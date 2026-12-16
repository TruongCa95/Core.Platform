using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>A teacher's pay for a month, computed from the timesheets as the Chấm công page shows it.</summary>
    public sealed record TeacherMonthPayroll(
        Guid TeacherId, int Year, int Month, IReadOnlyList<PayrollLine> Lines, int Sessions, decimal Gross, decimal Tax, decimal Net,
        string TaxLabel);
}
