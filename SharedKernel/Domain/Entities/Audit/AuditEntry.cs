namespace Domain.Entities.Audit
{
    /// <summary>One line of the audit trail. Written, never edited or deleted.</summary>
    public class AuditEntry : BaseEntity
    {
        public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;

        public Guid? ActorUserId { get; set; }

        /// <summary>The actor's name when the change was made, so the line stays readable after the account is gone.</summary>
        public string ActorName { get; set; } = string.Empty;

        public string Module { get; set; } = string.Empty;

        public string EntityType { get; set; } = string.Empty;

        public string? EntityKey { get; set; }

        public string Action { get; set; } = string.Empty;

        public string Summary { get; set; } = string.Empty;

        public string? Before { get; set; }

        public string? After { get; set; }

        public string? Reason { get; set; }

        /// <summary>The unit the change was made in; it decides who may read the line.</summary>
        public Guid? OrgUnitId { get; set; }

        public Guid? SubjectEmployeeId { get; set; }
    }
}
