namespace Modules.Approval.Application.Services
{
    /// <summary>What a Shadow run says would have happened (stored on the row; contract values).</summary>
    public static class ApprovalShadowOutcomes
    {
        public const string WouldStart = "WouldStart";
        public const string NoBinding = "NoBinding";
        public const string NeedsAssignment = "NeedsAssignment";
        public const string Error = "Error";
    }
}
