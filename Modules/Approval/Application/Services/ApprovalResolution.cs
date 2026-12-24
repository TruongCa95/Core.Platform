namespace Modules.Approval.Application.Services
{
    /// <summary>The result of finding the approvers of one level.</summary>
    /// <param name="Candidates">The exact people who may act (empty when the task needs an assignment).</param>
    /// <param name="Assignee">The one chosen person of an AssignedSingle level; null for a pool or when blocked.</param>
    /// <param name="NeedsAssignmentReason">Set when nobody can act; one of <see cref="ApprovalNeedsAssignmentReasons"/>.</param>
    /// <param name="SnapshotJson">Ids and reason codes only, for the task's resolution snapshot.</param>
    public sealed record ApprovalResolution(
        IReadOnlyList<Guid> Candidates, Guid? Assignee, string? NeedsAssignmentReason, IReadOnlyList<ApprovalExclusion> Excluded, string SnapshotJson)
    {
        public bool NeedsAssignment => NeedsAssignmentReason != null;
    }
}
