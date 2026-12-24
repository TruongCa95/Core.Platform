namespace Domain.Enums
{
    /// <summary>State of one submission attempt. InProgress, NeedsAssignment and ApplyFailed are the "active" states.</summary>
    public enum ApprovalInstanceStatus
    {
        InProgress = 1,

        /// <summary>The current task has no eligible approver; someone with TASK_MANAGE must assign one.</summary>
        NeedsAssignment = 2,

        /// <summary>Every level approved but the business change was refused; retry or reject back.</summary>
        ApplyFailed = 3,

        Approved = 4,
        Rejected = 5,
        Cancelled = 6,

        /// <summary>A completed approval undone by a later business change.</summary>
        Invalidated = 7
    }
}
