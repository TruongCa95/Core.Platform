using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>One version of a contract type's tax rule; it applies from its month until the next version.</summary>
    /// <param name="Editable">False when a month the version applies to is locked (Chốt công): changing it would change a closed month.</param>
    public sealed record TaxRuleDTO(
        Guid Id, Guid ContractTypeId, int EffectiveYear, int EffectiveMonth, TaxMethod Method, decimal Rate, decimal? Threshold,
        decimal PersonalDeduction, decimal DependentDeduction, IReadOnlyList<TaxBracket> Brackets, string Note, bool Editable);
}
