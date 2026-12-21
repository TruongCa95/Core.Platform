using Domain.Enums;

namespace Domain.Entities.Payroll
{
    /// <summary>
    /// An amount added to (or taken from) a teacher's pay of a month on top of what the timesheets give: a bonus or
    /// penalty set when approving, or a correction (e.g. of an earlier month) set when paying. It belongs to the
    /// <see cref="PayrollPayment"/> and is never edited: withdrawing the approval (or undoing "paid") removes it.
    /// </summary>
    public class PayrollAdjustment : BaseEntity
    {
        public Guid PaymentId { get; set; }

        public Guid TeacherId { get; set; }

        public int Year { get; set; }

        public int Month { get; set; }

        public PayrollAdjustmentStage Stage { get; set; }

        public PayrollAdjustmentKind Kind { get; set; }

        public PayrollAdjustmentTarget Target { get; set; }

        /// <summary>Always positive; <see cref="Kind"/> says whether it adds or subtracts.</summary>
        public decimal Amount { get; set; }

        /// <summary>Why; required, and shown to the teacher.</summary>
        public string Reason { get; set; } = string.Empty;
    }
}
