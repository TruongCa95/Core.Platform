using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using MediatR;
using Modules.Organization.Authorization;

namespace Modules.Organization.Application.Commands.SaveAssignment
{
    /// <summary>
    /// Assigns an employee to a position at a unit over a period (no <see cref="Id"/>), or changes an assignment. The
    /// unit (and, on a change, the former unit) must be in the caller's scope. Grants no permission.
    /// </summary>
    public sealed class SaveAssignmentCommand : IRequest<Guid>, IUnitScopedRequest, IReferencesOrgUnits
    {
        public Guid? Id { get; set; }

        public Guid EmployeeId { get; set; }

        public Guid OrgUnitId { get; set; }

        public Guid PositionId { get; set; }

        public DateTime EffectiveFrom { get; set; }

        public DateTime? EffectiveTo { get; set; }

        public string? Note { get; set; }

        [JsonIgnore]
        public string ScopePermission => OrganizationAuthorizationCatalog.AssignmentManage;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;

        public IEnumerable<Guid?> ReferencedOrgUnitIds() => new Guid?[] { OrgUnitId };
    }
}
