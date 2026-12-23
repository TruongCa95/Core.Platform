using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Organization.Authorization;

namespace Modules.Organization.Application.Commands.DeleteAssignment
{
    /// <summary>Removes an assignment that has not started yet; a started one is ended with a last day instead (history).</summary>
    public sealed class DeleteAssignmentCommand : IRequest<Unit>, IUnitScopedRequest
    {
        public Guid Id { get; set; }

        [JsonIgnore]
        public string ScopePermission => OrganizationAuthorizationCatalog.AssignmentManage;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
