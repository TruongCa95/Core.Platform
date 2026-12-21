using Domain.Entities.Payroll;
using Domain.Enums;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Services
{
    /// <summary>
    /// How bonuses, penalties and corrections change a month's pay. Into gross: the gross moves and the tax is computed
    /// again with the teacher's plan of that month (a negative gross is taxed as zero). Into net: added after tax.
    /// </summary>
    public static class PayrollAdjustments
    {
        public const string NegativeNetMessage = "Thực nhận sau điều chỉnh không được âm.";

        public static decimal Signed(PayrollAdjustmentKind kind, decimal amount) =>
            kind is PayrollAdjustmentKind.Penalty or PayrollAdjustmentKind.Deduction ? -amount : amount;

        public static (decimal Gross, decimal Net) Totals(IEnumerable<(PayrollAdjustmentKind Kind, PayrollAdjustmentTarget Target, decimal Amount)> adjustments)
        {
            decimal gross = 0, net = 0;
            foreach (var a in adjustments)
            {
                if (a.Target == PayrollAdjustmentTarget.Gross) gross += Signed(a.Kind, a.Amount);
                else net += Signed(a.Kind, a.Amount);
            }
            return (gross, net);
        }

        /// <summary>
        /// The pay after adjustments, from a gross and its tax. The tax is computed again only when the gross moves, so
        /// pay without gross adjustments keeps exactly the tax it had. <paramref name="carriedNet"/> is net already added
        /// at an earlier stage (the approval's adjustments into net, when paying).
        /// </summary>
        public static (decimal Gross, decimal Tax, decimal Net) Apply(
            decimal gross, decimal tax, decimal carriedNet, TaxPlan plan,
            IEnumerable<(PayrollAdjustmentKind Kind, PayrollAdjustmentTarget Target, decimal Amount)> adjustments)
        {
            var (intoGross, intoNet) = Totals(adjustments);
            if (intoGross != 0)
            {
                gross += intoGross;
                tax = plan.Compute(Math.Max(gross, 0));
            }
            return (gross, tax, gross - tax + carriedNet + intoNet);
        }

        public static IEnumerable<(PayrollAdjustmentKind, PayrollAdjustmentTarget, decimal)> Of(IEnumerable<PayrollAdjustmentInput> inputs) =>
            inputs.Select(i => (i.Kind, i.Target, i.Amount));

        public static IEnumerable<(PayrollAdjustmentKind, PayrollAdjustmentTarget, decimal)> Of(IEnumerable<PayrollAdjustment> rows) =>
            rows.Select(a => (a.Kind, a.Target, a.Amount));

        public static PayrollAdjustmentDTO ToDto(PayrollAdjustment a) =>
            new(a.Id, a.TeacherId, a.Stage, a.Kind, a.Target, a.Amount, Signed(a.Kind, a.Amount), a.Reason, a.CreatedBy,
                BuildingBlocks.Helpers.UtcDates.AsUtc(a.CreatedDate));

        public static PayrollAdjustment ToRow(PayrollAdjustmentInput input, PayrollPayment payment, PayrollAdjustmentStage stage, string username, DateTime now) => new()
        {
            PaymentId = payment.Id,
            TeacherId = payment.TeacherId,
            Year = payment.Year,
            Month = payment.Month,
            Stage = stage,
            Kind = input.Kind,
            Target = input.Target,
            Amount = input.Amount,
            Reason = input.Reason.Trim(),
            CreatedBy = username,
            UpdatedBy = username,
            CreatedDate = now,
            UpdatedDate = now,
        };

        /// <summary>A one-line Vietnamese description, for notifications: "Thưởng +500.000 ₫ (vào Gross): lý do".</summary>
        public static string Describe(PayrollAdjustmentKind kind, PayrollAdjustmentTarget target, decimal amount, string reason)
        {
            var label = kind switch
            {
                PayrollAdjustmentKind.Bonus => "Thưởng",
                PayrollAdjustmentKind.Penalty => "Phạt",
                PayrollAdjustmentKind.AddBack => "Bù thêm",
                PayrollAdjustmentKind.Deduction => "Trừ lại",
                _ => kind.ToString(),
            };
            var signed = Signed(kind, amount);
            var money = (signed < 0 ? "-" : "+") + BuildingBlocks.Helpers.MoneyFormat.Vnd(Math.Abs(signed));
            return $"{label} {money} ({(target == PayrollAdjustmentTarget.Gross ? "vào Gross, có tính thuế" : "vào Net")}): {reason.Trim()}";
        }
    }
}
