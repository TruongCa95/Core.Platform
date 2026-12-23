namespace Domain.Enums
{
    public enum WorkEntryStatus
    {
        Planned = 1,

        /// <summary>Called off; kept (with its reason) so the day shows why nobody works it.</summary>
        Cancelled = 2
    }
}
