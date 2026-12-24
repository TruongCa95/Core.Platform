namespace Domain.Entities.Approval
{
    /// <summary>
    /// A person who may act on a task, with the history of how they got there. Only current rows give access to the
    /// inbox and the notice; <see cref="NotifiedAt"/> makes a notice go out once per row.
    /// </summary>
    public class ApprovalTaskCandidate : BaseEntity
    {
        public Guid TaskId { get; set; }

        public Guid UserId { get; set; }

        public bool IsCurrent { get; set; } = true;

        public DateTime AddedAt { get; set; } = DateTime.UtcNow;

        /// <summary>Null when the resolver added the person.</summary>
        public Guid? AddedByUserId { get; set; }

        public string? AddReason { get; set; }

        public DateTime? RemovedAt { get; set; }

        public Guid? RemovedByUserId { get; set; }

        public string? RemovedReason { get; set; }

        public DateTime? NotifiedAt { get; set; }
    }
}
