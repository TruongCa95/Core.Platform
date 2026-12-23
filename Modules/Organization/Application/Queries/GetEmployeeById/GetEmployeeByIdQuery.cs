using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Organization.Application.Queries.GetListEmployee;
using Modules.Organization.Authorization;

namespace Modules.Organization.Application.Queries.GetEmployeeById
{
    /// <summary>One employee with all assignments; 404 when not visible in the caller's scope.</summary>
    public sealed class GetEmployeeByIdQuery : IRequest<EmployeeResult>, IUnitScopedRequest
    {
        public Guid Id { get; set; }

        [JsonIgnore]
        public string ScopePermission => OrganizationAuthorizationCatalog.EmployeeView;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
