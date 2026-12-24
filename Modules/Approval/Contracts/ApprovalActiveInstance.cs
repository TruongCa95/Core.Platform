using Domain.Enums;

namespace Modules.Approval.Contracts
{
    /// <summary>An instance as the owning module needs to see it.</summary>
    /// <param name="LevelCount">Levels of the pinned version (0 when not described).</param>
    /// <param name="CurrentLevelOrder">Order of the level now waiting, if any (described instances only).</param>
    /// <param name="CurrentLevelLabel">Label of the level now waiting, if any (described instances only).</param>
    /// <param name="EndReason">The reason given when the attempt was rejected or cancelled (described instances only).</param>
    public sealed record ApprovalActiveInstance(
        Guid InstanceId, string ProcessType, string BusinessKey, ApprovalInstanceStatus Status, int AttemptNo, int Year, int Month,
        Guid? SubjectUserId, Guid SubmittedByUserId, Guid DefinitionVersionId, string SnapshotRevision, Guid? OrgUnitId, int UnitCount,
        int LevelCount = 0, int? CurrentLevelOrder = null, string? CurrentLevelLabel = null, string? EndReason = null, bool SubmittedOnBehalf = false);
}
