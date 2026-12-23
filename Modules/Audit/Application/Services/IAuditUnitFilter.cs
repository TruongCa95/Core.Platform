using BuildingBlocks.Authorization.Enforcement;

namespace Modules.Audit.Application.Services
{
    /// <summary>Narrows a caller's unit scope to the unit a screen filtered on, including the units below it.</summary>
    public interface IAuditUnitFilter
    {
        Task<UnitScope> NarrowAsync(UnitScope scope, Guid? orgUnitId, CancellationToken cancellationToken = default);
    }
}
