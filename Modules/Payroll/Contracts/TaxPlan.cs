using BuildingBlocks.Helpers;
using System.Globalization;
using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>The tax rule that applies to one teacher for one month, ready to compute.</summary>
    public sealed record TaxPlan(
        Guid ContractTypeId,
        string ContractTypeName,
        TaxMethod Method,
        decimal Rate,
        decimal? Threshold,
        decimal PersonalDeduction,
        decimal DependentDeduction,
        IReadOnlyList<TaxBracket> Brackets,
        int Dependents)
    {
        /// <summary>The 2% that was hard-coded before; used only when no rule is configured at all.</summary>
        public static TaxPlan Fallback { get; } =
            new(Guid.Empty, "Mặc định", TaxMethod.Flat, 0.02m, null, 0, 0, Array.Empty<TaxBracket>(), 0);

        /// <summary>Short Vietnamese description shown next to the tax amount, e.g. "Cộng tác viên · 10% từ 2.000.000 ₫".</summary>
        public string Label => Method switch
        {
            TaxMethod.Flat => $"{ContractTypeName} · {Percent(Rate)}",
            TaxMethod.Threshold => $"{ContractTypeName} · {Percent(Rate)} từ {MoneyFormat.Vnd(Threshold ?? 0)}",
            TaxMethod.Progressive => $"{ContractTypeName} · lũy tiến",
            _ => ContractTypeName
        };

        public decimal Compute(decimal gross) => TaxCalculator.Compute(this, gross);

        private static string Percent(decimal rate) => (rate * 100m).ToString("0.##", CultureInfo.InvariantCulture) + "%";
    }
}
