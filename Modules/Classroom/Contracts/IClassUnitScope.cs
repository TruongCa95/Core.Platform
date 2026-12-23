using BuildingBlocks.Authorization.Enforcement;

namespace Modules.Classroom.Contracts
{
    /// <summary>Anything that belongs to a class (schedules, sessions, KPI) belongs to the unit of that class (HR extension, Phase 1).</summary>
    public interface IClassUnitScope
    {
        /// <exception cref="BuildingBlocks.Models.OperationNotAllowedException">A class is unknown or outside the scope (403).</exception>
        Task EnsureInScopeAsync(UnitScope scope, IEnumerable<Guid> classIds, CancellationToken cancellationToken = default);

        /// <summary>The ids among <paramref name="classIds"/> whose class is in the scope (all of them for All).</summary>
        Task<IReadOnlySet<Guid>> InScopeAsync(UnitScope scope, IEnumerable<Guid> classIds, CancellationToken cancellationToken = default);
    }
}
