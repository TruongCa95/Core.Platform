namespace Modules.Approval.Contracts
{
    /// <summary>
    /// What the adapter is told when a request ends: built from the attempt as it is being saved in the same unit of
    /// work, so the adapter can re-check that every level was approved before it changes anything.
    /// </summary>
    /// <param name="LevelCount">Levels of the pinned version.</param>
    /// <param name="ApprovedLevelOrders">Orders of the levels that have an Approve action in this attempt.</param>
    /// <param name="IsCancellation">The rejection comes from an administrator cancelling the request.</param>
    public sealed record ApprovalOutcome(
        Guid InstanceId, string ProcessType, ApprovalSubject Subject, int AttemptNo, Guid DefinitionVersionId, string SnapshotRevision,
        Guid SubmittedByUserId, Guid? ActorUserId, int LevelCount, IReadOnlyList<int> ApprovedLevelOrders, string? Reason, bool IsCancellation = false)
    {
        /// <summary>True when the version has at least one level and every level (1..n) has an approval.</summary>
        public bool AllLevelsApproved =>
            LevelCount > 0 && ApprovedLevelOrders.Distinct().Count() == LevelCount && Enumerable.Range(1, LevelCount).All(ApprovedLevelOrders.Contains);
    }
}
