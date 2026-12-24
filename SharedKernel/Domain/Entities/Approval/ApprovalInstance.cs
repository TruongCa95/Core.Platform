using Domain.Enums;

namespace Domain.Entities.Approval
{
    /// <summary>One submission attempt of one business record. A resubmission creates a new row (AttemptNo + 1).</summary>
    public class ApprovalInstance : BaseEntity
    {
        public string ProcessType { get; set; } = string.Empty;

        /// <summary>Built by the adapter, e.g. TS:{teacherUserId}:2026-12.</summary>
        public string BusinessKey { get; set; } = string.Empty;

        public int AttemptNo { get; set; } = 1;

        public Guid? PreviousInstanceId { get; set; }

        /// <summary><c>ProcessType|BusinessKey</c> while the attempt is active, NULL once it has ended (unique per tenant).</summary>
        public string? ActiveKey { get; set; }

        public ApprovalInstanceStatus Status { get; set; } = ApprovalInstanceStatus.InProgress;

        public Guid? SubjectUserId { get; set; }

        public Guid? SubjectEmployeeId { get; set; }

        public Guid SubmittedByUserId { get; set; }

        public bool SubmittedOnBehalf { get; set; }

        public string? OnBehalfReasonCode { get; set; }

        public string? OnBehalfNote { get; set; }

        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

        public int Year { get; set; }

        public int Month { get; set; }

        /// <summary>The single involved unit; null when several or none yet.</summary>
        public Guid? OrgUnitId { get; set; }

        public int UnitCount { get; set; }

        /// <summary>The version the attempt runs on, pinned at submit.</summary>
        public Guid DefinitionVersionId { get; set; }

        /// <summary>Title and safe counts as JSON. Never money.</summary>
        public string SnapshotJson { get; set; } = string.Empty;

        public string SnapshotRevision { get; set; } = string.Empty;

        public int Version { get; set; } = 1;
    }
}
