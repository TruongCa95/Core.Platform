using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>The salary rate table, as the payroll report and the Chấm công page both apply it.</summary>
    public sealed class SessionRates
    {
        private readonly Dictionary<LevelEnums, List<SessionRate>> _byLevel;

        public SessionRates(IEnumerable<SessionRate> rates) =>
            _byLevel = rates.GroupBy(r => r.Level).ToDictionary(g => g.Key, g => g.ToList());

        /// <summary>
        /// The pay of one session: the rate of the level for that many students, capped at the largest student count
        /// of the level's rates. Zero when the level has no rate.
        /// </summary>
        public decimal For(LevelEnums level, int students)
        {
            if (!_byLevel.TryGetValue(level, out var rates) || rates.Count == 0) return 0;
            var maxStudent = rates.Max(r => r.Students);
            var target = students >= maxStudent ? maxStudent : students;
            return rates.Where(r => r.Students == target).Select(r => r.Money).FirstOrDefault();
        }
    }
}
