namespace Domain.Enums
{
    /// <summary>Whether a process runs through approval. Part of the API contract (the stored value is the number).</summary>
    public enum ApprovalMode
    {
        /// <summary>The legacy path; also what a missing setting means.</summary>
        Off = 0,

        /// <summary>The legacy path runs; the would-be resolution is recorded only (no business effect).</summary>
        Shadow = 1,

        /// <summary>Requests go through the published definition.</summary>
        Enforce = 2
    }
}
