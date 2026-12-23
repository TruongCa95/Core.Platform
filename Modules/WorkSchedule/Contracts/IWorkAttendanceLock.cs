namespace Modules.WorkSchedule.Contracts
{
    /// <summary>
    /// Whether a work session already has closed attendance, so the schedule must no longer change it. Phase 2 has no
    /// attendance, so the registered answer is "never locked"; Phase 3 replaces it with the real one.
    /// </summary>
    public interface IWorkAttendanceLock
    {
        /// <summary>True when the session (its stable <paramref name="sourceKey"/>) is closed for changes.</summary>
        Task<bool> IsLockedAsync(string sourceKey, CancellationToken cancellationToken = default);
    }
}
