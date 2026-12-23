namespace Domain.Enums
{
    /// <summary>Why a <c>WorkScheduleEntries</c> row exists: rule-generated sessions are computed, never stored.</summary>
    public enum WorkEntryOrigin
    {
        /// <summary>A one-off shift that belongs to no rule.</summary>
        Manual = 1,

        /// <summary>An exception to one session a rule generates (cancelled, changed hours or another person).</summary>
        Override = 2
    }
}
