namespace Modules.WorkSchedule.Application.Services
{
    /// <summary>
    /// Finds work sessions that overlap the teaching schedule of the same person (D2-5). Only a warning: nothing is
    /// changed, nothing is paid twice. Employees without a login have no teaching sessions.
    /// </summary>
    public interface IWorkConflictFinder
    {
        /// <param name="includeReviewed">Also return the overlaps a manager has already accepted.</param>
        Task<IReadOnlyList<WorkConflict>> FindAsync(IReadOnlyList<WorkOccurrence> sessions, bool includeReviewed = false, CancellationToken cancellationToken = default);
    }
}
