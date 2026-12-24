namespace Modules.Approval.Application.Services
{
    /// <summary>Notification type codes of the approval module (contract values, stored with each notification).</summary>
    public static class ApprovalNoticeTypes
    {
        public const string TaskAssigned = "APPROVAL_TASK_ASSIGNED";
        public const string Rejected = "APPROVAL_REJECTED";
        public const string NeedsAssignment = "APPROVAL_NEEDS_ASSIGNMENT";
        public const string ApplyFailed = "APPROVAL_APPLY_FAILED";
        public const string SubmittedOnBehalf = "APPROVAL_SUBMITTED_ON_BEHALF";

        /// <summary>The page the bell opens; the instance id goes in the query (<c>id=</c>).</summary>
        public const string TargetRoute = "/approvals";
    }
}
