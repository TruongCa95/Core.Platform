namespace Modules.Approval.Application.Services
{
    /// <summary>Why a user was left out of a level's candidates (ids and these codes only are stored). Contract values.</summary>
    public static class ApprovalExclusionReasons
    {
        public const string NotEligible = "NotEligible";
        public const string Subject = "Subject";
        public const string Submitter = "Submitter";
        public const string EarlierLevel = "EarlierLevel";
    }
}
