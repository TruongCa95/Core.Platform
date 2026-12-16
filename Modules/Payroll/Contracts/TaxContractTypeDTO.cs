using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <param name="Teachers">Teachers whose profile in force this month is of this type.</param>
    /// <param name="Rules">Versions, newest first.</param>
    public sealed record TaxContractTypeDTO(
        Guid Id, string Code, string Name, string Description, bool IsDefault, int DisplayOrder, int Teachers,
        IReadOnlyList<TaxRuleDTO> Rules);
}
