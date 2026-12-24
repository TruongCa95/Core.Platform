namespace Domain.Enums
{
    /// <summary>What happens when several people are eligible.</summary>
    public enum ApprovalSelectionPolicy
    {
        /// <summary>Exactly one approver; several candidates need a tie-break or a manual assignment.</summary>
        AssignedSingle = 1,

        /// <summary>Every eligible candidate (capped) sees the task; the first to act completes the level.</summary>
        CandidatePoolAnyOne = 2
    }
}
