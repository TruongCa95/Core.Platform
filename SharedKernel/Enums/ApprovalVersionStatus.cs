namespace Domain.Enums
{
    /// <summary>Draft is editable; Published and Retired versions are immutable.</summary>
    public enum ApprovalVersionStatus
    {
        Draft = 1,
        Published = 2,
        Retired = 3
    }
}
