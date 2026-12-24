using BuildingBlocks.Identity;

namespace Modules.Approval.Application.Services
{
    /// <summary>
    /// Who may act on approval tasks, from the auth service's own rule (holders of <c>APPROVAL.TASK_ACT</c> in a unit, or
    /// tenant-wide): the same test is used to find candidates, when somebody acts and when a task is assigned by hand.
    /// Answers are cached for the request.
    /// </summary>
    public interface IApprovalEligibility
    {
        /// <summary>Holders in the unit (tenant-wide holders included); with a null unit, tenant-wide holders only.</summary>
        Task<IReadOnlyList<DirectoryUser>> HoldersAsync(Guid? orgUnitId, bool includeAdministrators, CancellationToken cancellationToken = default);

        /// <summary>The users eligible in every one of the units (the intersection); null element = tenant-wide.</summary>
        Task<IReadOnlySet<Guid>> EligibleInAllAsync(IReadOnlyList<Guid?> scopeUnits, bool includeAdministrators, CancellationToken cancellationToken = default);

        Task<bool> IsEligibleAsync(Guid userId, IReadOnlyList<Guid?> scopeUnits, bool includeAdministrators, CancellationToken cancellationToken = default);
    }
}
