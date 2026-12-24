using Domain.Enums;

namespace Domain.Entities.Approval
{
    /// <summary>One line of the append-only history of an attempt. Never edited or deleted.</summary>
    public class ApprovalAction : BaseEntity
    {
        public Guid InstanceId { get; set; }

        public Guid? TaskId { get; set; }

        public ApprovalActionKind Kind { get; set; }

        /// <summary>Null when the system acted.</summary>
        public Guid? ActorUserId { get; set; }

        public ApprovalInstanceStatus? FromStatus { get; set; }

        public ApprovalInstanceStatus? ToStatus { get; set; }

        public string? Reason { get; set; }

        public Guid DefinitionVersionId { get; set; }

        /// <summary>Unique per tenant: a retry with the same key finds the first result instead of acting twice.</summary>
        public string IdempotencyKey { get; set; } = string.Empty;

        public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    }
}
