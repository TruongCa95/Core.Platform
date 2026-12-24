namespace Domain.Entities.Approval
{
    /// <summary>
    /// Evidence of Shadow mode: what the approval flow would have done for a submission that went through the legacy path.
    /// Written by the approval module only; it has no business effect (no instance, task, notice or audit line). Ids and
    /// reason codes only, no money.
    /// </summary>
    public class ApprovalShadowRun : BaseEntity
    {
        public string ProcessType { get; set; } = string.Empty;

        public string BusinessKey { get; set; } = string.Empty;

        public int Year { get; set; }

        public int Month { get; set; }

        /// <summary>The binding the submission would have run on; null when nothing is published for it.</summary>
        public Guid? DefinitionVersionId { get; set; }

        /// <summary>The involved units, comma separated (empty while unresolved).</summary>
        public string UnitIds { get; set; } = string.Empty;

        /// <summary>One of the outcome codes of the approval module (WouldStart, NoBinding, NeedsAssignment, Error).</summary>
        public string Outcome { get; set; } = string.Empty;

        /// <summary>Candidates of level 1 and the blocking reason, as JSON of ids and codes.</summary>
        public string ResolutionJson { get; set; } = string.Empty;

        public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    }
}
