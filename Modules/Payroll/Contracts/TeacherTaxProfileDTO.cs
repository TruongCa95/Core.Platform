using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>One version of a teacher's contract type; it applies from its month until the next version.</summary>
    public sealed record TeacherTaxProfileDTO(
        Guid Id, Guid TeacherId, Guid ContractTypeId, int Dependents, int EffectiveYear, int EffectiveMonth, string Note, bool Editable);
}
