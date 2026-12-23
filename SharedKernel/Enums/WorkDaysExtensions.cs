namespace Domain.Enums
{
    public static class WorkDaysExtensions
    {
        /// <summary>The flag of a weekday.</summary>
        public static WorkDays Of(DayOfWeek day) => day switch
        {
            DayOfWeek.Monday => WorkDays.Monday,
            DayOfWeek.Tuesday => WorkDays.Tuesday,
            DayOfWeek.Wednesday => WorkDays.Wednesday,
            DayOfWeek.Thursday => WorkDays.Thursday,
            DayOfWeek.Friday => WorkDays.Friday,
            DayOfWeek.Saturday => WorkDays.Saturday,
            _ => WorkDays.Sunday
        };
    }
}
