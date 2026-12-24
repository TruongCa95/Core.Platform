namespace Modules.Approval.Application.Services
{
    /// <summary>
    /// Separation of duties, always by user id: the subject, the actual submitter and, within one attempt, whoever approved
    /// another level never act on a level (doc 05 §3). Applied when candidates are found and again when somebody acts.
    /// </summary>
    public static class ApprovalSeparationOfDuties
    {
        /// <summary>The reason code the user is excluded for, or null when they may act.</summary>
        public static string? Check(Guid user, Guid? subjectUserId, Guid submitterUserId, IEnumerable<Guid> approversOfOtherLevels)
        {
            if (subjectUserId == user) return ApprovalExclusionReasons.Subject;
            if (submitterUserId == user) return ApprovalExclusionReasons.Submitter;
            return approversOfOtherLevels.Contains(user) ? ApprovalExclusionReasons.EarlierLevel : null;
        }
    }
}
