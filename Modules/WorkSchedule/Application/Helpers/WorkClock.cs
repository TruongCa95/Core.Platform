using System.Globalization;

namespace Modules.WorkSchedule.Application.Helpers
{
    /// <summary>Clock times of shifts travel as "HH:mm" text (no seconds, no day part).</summary>
    public static class WorkClock
    {
        public const string Format = @"hh\:mm";

        public static bool TryParse(string? text, out TimeSpan time)
        {
            time = default;
            if (string.IsNullOrWhiteSpace(text)) return false;
            return TimeSpan.TryParseExact(text.Trim(), new[] { @"hh\:mm", @"h\:mm" }, CultureInfo.InvariantCulture, out time)
                   && time >= TimeSpan.Zero && time < TimeSpan.FromDays(1);
        }

        public static string Text(TimeSpan time) => time.ToString(Format, CultureInfo.InvariantCulture);
    }
}
