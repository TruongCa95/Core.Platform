using BuildingBlocks.Helpers;
using System.Globalization;
using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>The tax arithmetic, with no data access (so every method is unit-tested on its own).</summary>
    public static class TaxCalculator
    {
        public static decimal Compute(TaxPlan plan, decimal gross)
        {
            if (gross <= 0) return 0;
            var tax = plan.Method switch
            {
                TaxMethod.Flat => gross * plan.Rate,
                TaxMethod.Threshold => gross >= (plan.Threshold ?? 0) ? gross * plan.Rate : 0,
                TaxMethod.Progressive => Progressive(plan, gross),
                _ => 0
            };
            return Math.Round(tax, 2, MidpointRounding.AwayFromZero);
        }

        /// <summary>Taxable income = gross − personal deduction − dependants × dependant deduction; then band by band.</summary>
        private static decimal Progressive(TaxPlan plan, decimal gross)
        {
            var taxable = gross - plan.PersonalDeduction - plan.Dependents * plan.DependentDeduction;
            if (taxable <= 0) return 0;
            decimal tax = 0, lower = 0;
            foreach (var bracket in plan.Brackets)
            {
                var upper = bracket.UpTo ?? decimal.MaxValue;
                if (upper <= lower) continue;
                tax += (Math.Min(taxable, upper) - lower) * bracket.Rate;
                if (taxable <= upper) return tax;
                lower = upper;
            }
            return tax;
        }

        /// <summary>Why a rule cannot be used, or null when it is valid. Messages are in Vietnamese for the screen.</summary>
        public static string? Validate(TaxMethod method, decimal rate, decimal? threshold, decimal personal, decimal dependent, IReadOnlyList<TaxBracket> brackets)
        {
            if (!Enum.IsDefined(method)) return "Cách tính không hợp lệ.";
            if (method is TaxMethod.Flat or TaxMethod.Threshold && (rate < 0 || rate > 1)) return "Thuế suất phải từ 0% đến 100%.";
            if (method == TaxMethod.Threshold && (threshold is null || threshold < 0)) return "Cần nhập ngưỡng thu nhập (từ 0 trở lên).";
            if (method != TaxMethod.Progressive) return null;
            if (personal < 0 || dependent < 0) return "Mức giảm trừ không được âm.";
            if (brackets.Count == 0) return "Biểu lũy tiến cần ít nhất một bậc.";
            decimal previous = 0;
            for (var i = 0; i < brackets.Count; i++)
            {
                var b = brackets[i];
                if (b.Rate < 0 || b.Rate > 1) return $"Bậc {i + 1}: thuế suất phải từ 0% đến 100%.";
                var last = i == brackets.Count - 1;
                if (last != (b.UpTo is null)) return "Chỉ bậc cuối cùng được để trống mức trần (không giới hạn).";
                if (b.UpTo is { } upTo && upTo <= previous) return $"Bậc {i + 1}: mức trần phải lớn hơn bậc trước.";
                previous = b.UpTo ?? previous;
            }
            return null;
        }
    }
}
