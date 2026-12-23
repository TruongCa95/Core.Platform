namespace Domain.Enums
{
    /// <summary>What a row of the work schedule change log records.</summary>
    public enum WorkScheduleAction
    {
        ShiftCreated = 1,
        ShiftUpdated = 2,
        RuleCreated = 3,
        RuleEnded = 4,
        RuleReplaced = 5,
        EntryCreated = 6,
        OccurrenceCancelled = 7,
        OccurrenceChanged = 8,
        OccurrenceSubstituted = 9,
        ConflictReviewed = 10
    }
}
