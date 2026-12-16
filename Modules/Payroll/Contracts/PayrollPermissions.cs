using Modules.Payroll.Authorization;

namespace Modules.Payroll.Contracts
{
    /// <summary>
    /// Payroll permission codes other modules may need (e.g. Timesheet tells the payroll approvers a month is ready),
    /// exposed through Contracts so no module depends on Payroll's Authorization namespace.
    /// </summary>
    public static class PayrollPermissions
    {
        public const string PaymentApprove = PayrollAuthorizationCatalog.PaymentApprove;
    }
}
