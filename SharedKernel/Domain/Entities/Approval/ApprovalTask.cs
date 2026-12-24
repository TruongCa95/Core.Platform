using Domain.Enums;

namespace Domain.Entities.Approval
{
    /// <summary>The approval work of one level of one attempt.</summary>
    public class ApprovalTask : BaseEntity
    {
        public Guid InstanceId { get; set; }

        public Guid StepKey { get; set; }

        public int LevelOrder { get; set; }

        /// <summary>Copy of the level's label (shown in lists and notices).</summary>
        public string LevelLabel { get; set; } = string.Empty;

        public ApprovalTaskStatus Status { get; set; } = ApprovalTaskStatus.Pending;

        public Guid? AssigneeUserId { get; set; }

        /// <summary>How the candidates were found: ids and reason codes only.</summary>
        public string ResolutionSnapshot { get; set; } = string.Empty;

        public string? NeedsAssignmentReason { get; set; }

        public int Version { get; set; } = 1;
    }
}
