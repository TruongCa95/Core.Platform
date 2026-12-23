namespace Domain.Enums
{
    /// <summary>The weekdays a weekly rule repeats on (one bit each, Monday first).</summary>
    [Flags]
    public enum WorkDays
    {
        None = 0,
        Monday = 1,
        Tuesday = 2,
        Wednesday = 4,
        Thursday = 8,
        Friday = 16,
        Saturday = 32,
        Sunday = 64,
        All = 127
    }
}
