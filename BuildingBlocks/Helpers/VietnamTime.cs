namespace BuildingBlocks.Helpers
{
    /// <summary>
    /// Vietnam local time (UTC+7, no daylight saving), whatever the server's own time zone is. Business dates such as
    /// "this month", "today" or a closing date shown to people are Vietnamese dates.
    /// </summary>
    public static class VietnamTime
    {
        /// <summary>Windows and Linux/IANA ids of the same zone; UTC only if neither is installed.</summary>
        public static TimeZoneInfo Zone { get; } = FindZone("SE Asia Standard Time", "Asia/Ho_Chi_Minh");

        public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);

        public static DateTime Today => Now.Date;

        /// <summary>A UTC moment (also one read back from MySQL without a kind) as Vietnam local time.</summary>
        public static DateTime FromUtc(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

        /// <summary>A UTC moment written for people, by default "HH:mm dd/MM/yyyy" in Vietnam time.</summary>
        public static string Format(DateTime utc, string format = "HH:mm dd/MM/yyyy") => FromUtc(utc).ToString(format);

        private static TimeZoneInfo FindZone(params string[] ids)
        {
            foreach (var id in ids)
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
                catch (TimeZoneNotFoundException) { }
                catch (InvalidTimeZoneException) { }
            }
            return TimeZoneInfo.Utc;
        }
    }
}
