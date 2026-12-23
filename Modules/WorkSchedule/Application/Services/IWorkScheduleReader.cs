using BuildingBlocks.Authorization.Enforcement;

namespace Modules.WorkSchedule.Application.Services
{
    /// <summary>Loads the stored rules and exceptions of a period and turns them into sessions (see <see cref="IWorkScheduleCalculator"/>).</summary>
    public interface IWorkScheduleReader
    {
        /// <summary>
        /// The sessions that start from <paramref name="from"/> to <paramref name="to"/> (both days included, at most
        /// <see cref="IWorkScheduleCalculator.MaxRangeDays"/>), limited to the units of <paramref name="scope"/>, and to one
        /// person when <paramref name="employeeId"/> is given (a substitute works the session, not the person it was made for).
        /// </summary>
        Task<IReadOnlyList<WorkOccurrence>> GetAsync(DateTime from, DateTime to, UnitScope scope, Guid? employeeId = null,
            CancellationToken cancellationToken = default);
    }
}
