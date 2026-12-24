namespace Modules.Approval.Application.Services
{
    /// <summary>Why a task has no approver (stored on the task, shown in the monitor). Contract values.</summary>
    public static class ApprovalNeedsAssignmentReasons
    {
        public const string UnitUnresolved = "UnitUnresolved";
        public const string NoCandidate = "NoCandidate";
        public const string NoCandidateForAllUnits = "NoCandidateForAllUnits";
        public const string AllExcludedBySoD = "AllExcludedBySoD";
        public const string Ambiguous = "Ambiguous";
        public const string AssigneeInactive = "AssigneeInactive";
        public const string PoolTooLarge = "PoolTooLarge";
    }
}
