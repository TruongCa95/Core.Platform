namespace BuildingBlocks.Helpers
{
    /// <summary>A month as year and 1-12, the unit of closing, payroll and tax versions.</summary>
    public static class CalendarMonth
    {
        public const int MinYear = 2000;
        public const int MaxYear = 2100;

        public static bool IsValid(int year, int month) => year is >= MinYear and <= MaxYear && month is >= 1 and <= 12;

        /// <summary>yyyymm, so months compare and sort as numbers (202611 &lt; 202612 &lt; 202701).</summary>
        public static int Key(int year, int month) => year * 100 + month;

        /// <summary>This month in Vietnam, as <see cref="Key"/>.</summary>
        public static int CurrentKey()
        {
            var today = VietnamTime.Today;
            return Key(today.Year, today.Month);
        }

        /// <summary>"MM/yyyy" of a <see cref="Key"/>.</summary>
        public static string Label(int key) => $"{key % 100:00}/{key / 100}";
    }
}
