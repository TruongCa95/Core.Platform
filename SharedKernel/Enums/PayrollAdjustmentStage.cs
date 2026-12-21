namespace Domain.Enums
{
    /// <summary>When an adjustment was added: by the approver when approving, or by accounting when marking paid.</summary>
    public enum PayrollAdjustmentStage
    {
        Approval = 1,
        Payment = 2,
    }
}
