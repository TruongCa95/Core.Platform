

namespace Modules.Payroll.Contracts
{
    /// <param name="ClosingStatus">The teacher's Chốt công status of the month: Submitted, Finalized, Reopened, or null.</param>
    /// <param name="Payment">Null while not approved: the amounts are then computed live from the timesheets.</param>
    /// <param name="CanApprove">Finalized, not approved yet and not held by the approval flow.</param>
    /// <param name="ApprovalHeld">The month has an active request in the approval flow (shown as "Đang trong luồng duyệt"); false while the flow is off.</param>
    /// <param name="Gross">For a paid row the paid figures, for an approved row the approved ones (adjustments included).</param>
    /// <param name="LiveNet">For an approved row whose live figure now differs from the timesheet pay it was approved on
    /// (timesheets or rates changed after approval); adjustments are not part of that comparison.</param>
    public sealed record PayrollReportRowDTO(
        Guid TeacherId, string TeacherName, string Email, string? ClosingStatus, int Sessions, decimal Gross, decimal Tax, decimal Net,
        string TaxLabel, IReadOnlyList<PayrollLine> Lines, PayrollPaymentInfoDTO? Payment, bool CanApprove, decimal? LiveNet, bool ApprovalHeld = false);
}
