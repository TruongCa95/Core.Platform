namespace Modules.Payroll.Application.Services
{
    /// <summary>Action codes this module writes to the audit trail (machine-readable; the wording is in the messages class).</summary>
    public static class PayrollAuditActions
    {
        public const string PaymentApproved = "PaymentApproved";
        public const string PaymentPaid = "PaymentPaid";
        public const string PaymentRevoked = "PaymentRevoked";
        public const string PaymentPaidUndone = "PaymentPaidUndone";
        public const string KpiRequested = "KpiRequested";
        public const string KpiApproved = "KpiApproved";
        public const string KpiRejected = "KpiRejected";
        public const string Created = "Created";
        public const string Updated = "Updated";
        public const string Deleted = "Deleted";
    }
}
