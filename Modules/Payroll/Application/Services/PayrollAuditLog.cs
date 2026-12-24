using BuildingBlocks.Audit;
using BuildingBlocks.Helpers;
using Domain.Entities.Payroll;
using Domain.Enums;
using Modules.Payroll.Application.Messages;
using Modules.Payroll.Authorization;

namespace Modules.Payroll.Application.Services
{
    /// <summary>
    /// Words the changes of Payroll in Vietnamese and hands them to the audit trail. Pay lines carry no unit, so only a
    /// tenant-wide holder of AUDIT.VIEW can read them (amounts stay with those who may see amounts). No notice is attached:
    /// the handlers already tell the people concerned.
    /// </summary>
    public sealed class PayrollAuditLog
    {
        private readonly IAuditTrail _audit;

        public PayrollAuditLog(IAuditTrail audit) => _audit = audit;

        /// <summary>The approval, payment, withdrawal or undo of one teacher's pay for a month.</summary>
        public Task PaymentAsync(string action, PayrollPayment payment, string? teacherName, string? before, IEnumerable<string>? adjustmentLines,
            string? reason, CancellationToken cancellationToken)
        {
            var template = action switch
            {
                PayrollAuditActions.PaymentApproved => PayrollAuditMessages.PaymentApproved,
                PayrollAuditActions.PaymentPaid => PayrollAuditMessages.PaymentPaid,
                PayrollAuditActions.PaymentRevoked => PayrollAuditMessages.PaymentRevoked,
                _ => PayrollAuditMessages.PaymentPaidUndone
            };
            var revoked = action == PayrollAuditActions.PaymentRevoked;
            var name = string.IsNullOrWhiteSpace(teacherName) ? PayrollAuditMessages.UnknownTeacher : teacherName;
            var lines = adjustmentLines?.ToList() ?? new List<string>();
            // A withdrawn approval has no state afterwards (no row means "waiting for approval").
            var after = revoked ? null
                : Describe(payment) + (lines.Count == 0 ? string.Empty
                    : PayrollAuditMessages.AdjustmentsSeparator + PayrollAuditMessages.AdjustmentsPrefix + string.Join(PayrollAuditMessages.AdjustmentsSeparator, lines));
            return _audit.RecordAsync(new AuditRecord(
                PayrollAuthorizationCatalog.ModuleCode, nameof(PayrollPayment), payment.Id.ToString(), action,
                string.Format(template, name, payment.Month, payment.Year), Before: before, After: after, Reason: reason), cancellationToken);
        }

        /// <summary>A class's KPI change was requested, approved or rejected. The line belongs to the class's unit.</summary>
        public Task KpiAsync(string action, string classCode, int year, int month, Guid? orgUnitId, KiEnums? current, KiEnums requested,
            string? reason, CancellationToken cancellationToken)
        {
            var template = action switch
            {
                PayrollAuditActions.KpiRequested => PayrollAuditMessages.KpiRequested,
                PayrollAuditActions.KpiApproved => PayrollAuditMessages.KpiApproved,
                _ => PayrollAuditMessages.KpiRejected
            };
            return _audit.RecordAsync(new AuditRecord(
                PayrollAuthorizationCatalog.ModuleCode, nameof(KpiChangeRequest), $"{classCode}:{year}-{month:00}", action,
                string.Format(template, classCode, month, year), orgUnitId,
                Before: string.Format(PayrollAuditMessages.KpiState, current is { } c ? KpiLabels.Of(c) : PayrollAuditMessages.KpiUnset),
                After: string.Format(PayrollAuditMessages.KpiState, KpiLabels.Of(requested)), Reason: reason), cancellationToken);
        }

        /// <summary>The current amounts of a payment: the paid ones once paid, the approved ones otherwise.</summary>
        public static string Describe(PayrollPayment payment)
        {
            var paid = payment.Status == PayrollPaymentStatus.Paid;
            return string.Format(PayrollAuditMessages.PaymentState,
                paid ? PayrollAuditMessages.StatePaid : PayrollAuditMessages.StateApproved,
                MoneyFormat.Vnd(paid ? payment.PaidGross ?? payment.Gross : payment.Gross),
                MoneyFormat.Vnd(paid ? payment.PaidTax ?? payment.Tax : payment.Tax),
                MoneyFormat.Vnd(paid ? payment.PaidNet ?? payment.Net : payment.Net));
        }
    }
}
