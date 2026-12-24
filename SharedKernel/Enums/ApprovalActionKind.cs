namespace Domain.Enums
{
    /// <summary>What one row of the append-only action history records.</summary>
    public enum ApprovalActionKind
    {
        Submitted = 1,
        Approved = 2,
        Rejected = 3,
        Assigned = 4,
        UnitsSet = 5,
        Blocked = 6,
        Cancelled = 7,
        Invalidated = 8,
        ApplySucceeded = 9,
        ApplyFailed = 10,
        ApplyRetried = 11,
        RejectedBack = 12
    }
}
