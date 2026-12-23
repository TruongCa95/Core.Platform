using Modules.WorkSchedule.Application.Queries.GetWorkSchedule;

namespace Modules.WorkSchedule.Application.Services
{
    /// <summary>Turns sessions into screen results: names of the person and position, and the warnings (no N+1: three lookups for the whole list).</summary>
    public interface IWorkOccurrenceMapper
    {
        Task<IReadOnlyList<WorkOccurrenceResult>> ToResultsAsync(IReadOnlyList<WorkOccurrence> sessions, CancellationToken cancellationToken = default);
    }
}
