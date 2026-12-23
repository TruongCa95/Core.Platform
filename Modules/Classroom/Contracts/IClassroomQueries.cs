using Domain.Enums;

namespace Modules.Classroom.Contracts
{
    /// <summary>Read access to classes for other modules, so they never read the Classrooms table themselves.</summary>
    public interface IClassroomQueries
    {
        /// <summary>The class, deleted ones included; null when it never existed.</summary>
        Task<ClassroomSummary?> FindAsync(Guid id, CancellationToken cancellationToken = default);

        /// <summary>The classes among <paramref name="ids"/> that exist (deleted ones included).</summary>
        Task<IReadOnlyList<ClassroomSummary>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

        /// <summary>Ids of the classes whose own teacher is <paramref name="teacherId"/> (deleted ones included).</summary>
        Task<IReadOnlyList<Guid>> GetIdsOfTeacherAsync(Guid teacherId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Ids of the classes of the given units (deleted ones included), for limiting another module's data to a
        /// caller's unit scope (HR extension). Classes without a unit are never in the result.
        /// </summary>
        Task<IReadOnlyList<Guid>> GetIdsInUnitsAsync(IReadOnlyCollection<Guid> orgUnitIds, CancellationToken cancellationToken = default);

        /// <summary>Every class of the tenant, deleted ones included.</summary>
        Task<IReadOnlyList<ClassroomSummary>> GetAllAsync(CancellationToken cancellationToken = default);
    }
}
