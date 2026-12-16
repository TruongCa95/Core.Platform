namespace BuildingBlocks.Helpers
{
    public static class UtcDates
    {
        /// <summary>
        /// Values read back from MySQL have no kind; marks a stored UTC value as UTC so JSON carries the "Z" and browsers
        /// convert it correctly. Does not shift the value.
        /// </summary>
        public static DateTime AsUtc(this DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

        public static DateTime? AsUtc(this DateTime? value) => value.HasValue ? value.Value.AsUtc() : null;
    }
}
