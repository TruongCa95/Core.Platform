

namespace Modules.Payroll.Contracts
{
    /// <param name="ClosingStatus">The teacher's Chốt công status of the month: Submitted, Finalized, Reopened, or null.</param>
    /// <param name="Payment">Null while not approved: the amounts are then computed live from the timesheets.</param>
    /// <param name="CanApprove">Finalized and not approved yet.</param>
    /// <param name="LiveNet">For an approved row whose live figure now differs (timesheets or rates changed after approval).</param>
    public sealed record PayrollReportRowDTO(
        Guid TeacherId, string TeacherName, string Email, string? ClosingStatus, int Sessions, decimal Gross, decimal Tax, decimal Net,
        string TaxLabel, IReadOnlyList<PayrollLine> Lines, PayrollPaymentInfoDTO? Payment, bool CanApprove, decimal? LiveNet);
}
