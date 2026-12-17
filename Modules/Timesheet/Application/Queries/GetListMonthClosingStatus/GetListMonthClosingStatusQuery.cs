using BuildingBlocks.Helpers;
using MediatR;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Queries.GetListMonthClosingStatus
{
    /// <summary>
    /// <see cref="GetMonthClosingStatus.GetMonthClosingStatusQuery"/> for several months in one call: the timesheet screen
    /// shows one card per month and used to ask once per card.
    /// </summary>
    public sealed class GetListMonthClosingStatusQuery : IRequest<List<MonthStatusDto>>
    {
        /// <summary>Most months one call may ask for (ten years).</summary>
        public const int MaxMonths = 120;

        /// <summary>Comma-separated "year-month" pairs, e.g. "2025-6,2025-7".</summary>
        public string? Months { get; set; }

        /// <summary>The requested months, or null when <see cref="Months"/> is empty or has an item that is not a real month.</summary>
        public List<(int Year, int Month)>? ParseMonths()
        {
            if (string.IsNullOrWhiteSpace(Months)) return null;
            var result = new List<(int Year, int Month)>();
            foreach (var item in Months.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = item.Split('-');
                if (parts.Length != 2
                    || !int.TryParse(parts[0], out var year)
                    || !int.TryParse(parts[1], out var month)
                    || !CalendarMonth.IsValid(year, month))
                {
                    return null;
                }
                result.Add((year, month));
            }
            return result.Count == 0 ? null : result;
        }
    }
}
