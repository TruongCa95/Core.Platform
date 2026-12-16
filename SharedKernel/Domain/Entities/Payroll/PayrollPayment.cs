using Domain.Enums;

namespace Domain.Entities.Payroll
{
    /// <summary>
    /// A teacher's pay for one month once it is approved: the amounts and their breakdown are copied at approval, so
    /// later changes to timesheets, salary rates, KPI or tax no longer change what was approved and paid.
    /// </summary>
    public class PayrollPayment : BaseEntity
    {
        public Guid TeacherId { get; set; }

        public int Year { get; set; }

        public int Month { get; set; }

        public PayrollPaymentStatus Status { get; set; } = PayrollPaymentStatus.Approved;

        public int Sessions { get; set; }

        /// <summary>Salary with KPI plus allowances, before tax.</summary>
        public decimal Gross { get; set; }

        public decimal Tax { get; set; }

        public decimal Net { get; set; }

        /// <summary>The tax rule used, e.g. "Cộng tác viên · 10% từ 2.000.000 ₫".</summary>
        public string TaxLabel { get; set; } = string.Empty;

        /// <summary>Breakdown per class, as JSON (see PayrollLine in the Payroll module).</summary>
        public string LinesJson { get; set; } = "[]";

        public Guid? ApprovedById { get; set; }

        public string ApprovedBy { get; set; } = string.Empty;

        public DateTime ApprovedAt { get; set; }

        public string ApprovalNote { get; set; } = string.Empty;

        public string PaidBy { get; set; } = string.Empty;

        /// <summary>When it was marked as paid (UTC).</summary>
        public DateTime? PaidAt { get; set; }

        /// <summary>The day the money was actually paid out, as entered by accounting.</summary>
        public DateTime? PaidOn { get; set; }

        public string PaymentNote { get; set; } = string.Empty;
    }
}
