using BuildingBlocks.Authorization.Enforcement;

namespace Modules.WorkSchedule.Application.Services
{
    /// <summary>Narrows a caller's unit scope to the unit a screen filtered on, including the units below it.</summary>
    public interface IWorkUnitFilter
    {
        /// <summary>The scope itself when <paramref name="orgUnitId"/> is null; else the part of it inside that unit and the units below it.</summary>
        Task<UnitScope> NarrowAsync(UnitScope scope, Guid? orgUnitId, CancellationToken cancellationToken = default);
    }
}
