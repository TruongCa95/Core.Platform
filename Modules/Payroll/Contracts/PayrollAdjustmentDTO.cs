using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>An adjustment as screens show it. <see cref="SignedAmount"/> is negative for a penalty or deduction.</summary>
    public sealed record PayrollAdjustmentDTO(
        Guid Id, Guid TeacherId, PayrollAdjustmentStage Stage, PayrollAdjustmentKind Kind, PayrollAdjustmentTarget Target,
        decimal Amount, decimal SignedAmount, string Reason, string CreatedBy, DateTime CreatedAt);
}
