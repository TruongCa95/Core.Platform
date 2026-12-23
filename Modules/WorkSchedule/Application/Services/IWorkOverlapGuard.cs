using Domain.Entities.WorkSchedule;

namespace Modules.WorkSchedule.Application.Services
{
    /// <summary>
    /// Two sessions of the same person must not share time, wherever they work (D2-4): refused (409) when saving.
    /// Cancelled sessions never clash. A rule without an end cannot be checked forever, so its first 13 weeks are
    /// checked, plus the days where the person's other rules and one-off shifts start later.
    /// </summary>
    public interface IWorkOverlapGuard
    {
        /// <param name="candidate">A rule about to be saved (new or changed).</param>
        /// <param name="ignoreRuleIds">Rules being replaced by it in the same change; their sessions do not count.</param>
        Task EnsureRuleFitsAsync(WorkScheduleRule candidate, string employeeName, IReadOnlyCollection<Guid> ignoreRuleIds, CancellationToken cancellationToken = default);

        /// <param name="candidate">One session about to be saved; the stored session with the same key does not count.</param>
        Task EnsureSessionFitsAsync(WorkOccurrence candidate, string employeeName, CancellationToken cancellationToken = default);
    }
}
