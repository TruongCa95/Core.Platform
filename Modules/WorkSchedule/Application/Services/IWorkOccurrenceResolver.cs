using BuildingBlocks.Authorization.Enforcement;

namespace Modules.WorkSchedule.Application.Services
{
    /// <summary>Finds the session a key names, and gives the stored row that holds changes to it.</summary>
    public interface IWorkOccurrenceResolver
    {
        /// <summary>
        /// The session of <paramref name="sourceKey"/>. A key that is not one of ours is a 400; a session that does not
        /// exist, or is in a unit outside <paramref name="scope"/>, is a 404 (it is not revealed).
        /// </summary>
        Task<ResolvedOccurrence> ResolveAsync(string sourceKey, UnitScope scope, CancellationToken cancellationToken = default);

        /// <summary>The row to change: the stored exception, or a new one made from the rule's session (staged, not saved).</summary>
        Task<Domain.Entities.WorkSchedule.WorkScheduleEntry> EditableEntryAsync(ResolvedOccurrence resolved, CancellationToken cancellationToken = default);
    }
}
