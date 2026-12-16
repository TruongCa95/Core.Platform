using System.Globalization;

namespace BuildingBlocks.Helpers
{
    public static class MoneyFormat
    {
        private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

        /// <summary>An amount in đồng for people, e.g. "1.250.000 ₫" (no decimals).</summary>
        public static string Vnd(decimal value) => value.ToString("#,0", Vietnamese) + " ₫";
    }
}
