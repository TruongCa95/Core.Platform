using BuildingBlocks.Helpers;
using Domain.Enums;
using System.Text.Json;
using Domain.Entities.Payroll;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Services
{
    /// <summary>Helpers shared by the payroll payment and revenue handlers.</summary>
    public static class PayrollPayments
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        public static string WriteLines(IEnumerable<PayrollLine> lines) => JsonSerializer.Serialize(lines, Json);

        public static IReadOnlyList<PayrollLine> ReadLines(string json)
        {
            try { return JsonSerializer.Deserialize<List<PayrollLine>>(string.IsNullOrWhiteSpace(json) ? "[]" : json, Json) ?? new(); }
            catch (JsonException) { return Array.Empty<PayrollLine>(); }
        }

        /// <summary>
        /// A teacher's month can be approved once the teacher has submitted it (before or after the closing date) or the
        /// admin has finalized it: in both states the teacher can no longer change it (TimesheetLockRules), and once pay is
        /// approved the month cannot be reopened (ReopenTimesheetMonth refuses while a payment exists).
        /// </summary>
        public static bool IsReadyForApproval(TimesheetSubmissionStatus? status) =>
            status is TimesheetSubmissionStatus.Submitted or TimesheetSubmissionStatus.Finalized;

        public static PayrollPaymentInfoDTO ToInfo(PayrollPayment p) => new(
            p.Status.ToString(), p.ApprovedBy, p.ApprovedAt.AsUtc(), p.ApprovalNote, p.PaidBy, p.PaidAt.AsUtc(), p.PaidOn, p.PaymentNote);


    }
}
