

namespace Modules.Payroll.Contracts
{
    /// <summary>Where a teacher's pay of the month is in the payment flow; null on a row means not approved yet.</summary>
    public sealed record PayrollPaymentInfoDTO(
        string Status, string ApprovedBy, DateTime ApprovedAt, string ApprovalNote, string PaidBy, DateTime? PaidAt, DateTime? PaidOn,
        string PaymentNote, decimal ApprovedGross, decimal ApprovedTax, decimal ApprovedNet, decimal? PaidGross, decimal? PaidTax, decimal? PaidNet,
        IReadOnlyList<PayrollAdjustmentDTO> Adjustments);
}
