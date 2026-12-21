using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>An amount to add to one teacher's pay when approving or paying. <see cref="Amount"/> is positive; the kind gives the sign.</summary>
    public sealed class PayrollAdjustmentInput
    {
        public Guid TeacherId { get; set; }
        public PayrollAdjustmentKind Kind { get; set; }
        public PayrollAdjustmentTarget Target { get; set; } = PayrollAdjustmentTarget.Net;
        public decimal Amount { get; set; }
        public string Reason { get; set; } = string.Empty;
    }
}
