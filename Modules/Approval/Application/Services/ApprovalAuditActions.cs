namespace Modules.Approval.Application.Services
{
    /// <summary>Machine-readable <c>Action</c> values of the approval lines in the audit trail (at most 40 characters).</summary>
    public static class ApprovalAuditActions
    {
        public const string DefinitionCreated = "DefinitionCreated";
        public const string DraftSaved = "DraftSaved";
        public const string VersionCopied = "VersionCopied";
        public const string VersionPublished = "VersionPublished";
        public const string VersionRetired = "VersionRetired";
        public const string ModeChanged = "ModeChanged";
        public const string Submitted = "Submitted";
        public const string Approved = "Approved";
        public const string Rejected = "Rejected";
        public const string Assigned = "Assigned";
        public const string UnitsSet = "UnitsSet";
        public const string Blocked = "Blocked";
        public const string Cancelled = "Cancelled";
        public const string Invalidated = "Invalidated";
        public const string ApplySucceeded = "ApplySucceeded";
        public const string ApplyFailed = "ApplyFailed";
        public const string ApplyRetried = "ApplyRetried";
        public const string RejectedBack = "RejectedBack";

        public const string EntityInstance = "ApprovalInstance";
        public const string EntityDefinition = "ApprovalDefinition";
        public const string EntitySetting = "ApprovalProcessSetting";
    }
}
