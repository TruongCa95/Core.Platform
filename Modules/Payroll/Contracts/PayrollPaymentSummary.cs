namespace Modules.Payroll.Contracts
{
    /// <summary>
    /// A teacher's approved (or paid) pay of a month as other modules show it: the take-home figure that counts (paid
    /// once paid, else approved) and every bonus, penalty or correction with its reason.
    /// </summary>
    public sealed record PayrollPaymentSummary(
        Guid TeacherId, int Year, int Month, string Status, decimal ApprovedNet, decimal? PaidNet, decimal FinalNet,
        IReadOnlyList<PayrollAdjustmentDTO> Adjustments);
}
