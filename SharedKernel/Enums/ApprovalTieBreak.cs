namespace Domain.Enums
{
    public enum ApprovalTieBreak
    {
        None = 0,

        /// <summary>Take the first eligible user in the configured order (SpecificUser levels only).</summary>
        ConfiguredOrder = 1
    }
}
