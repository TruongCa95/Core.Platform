using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Models;
using Domain.Enums;
using MediatR;
using Modules.Organization.Authorization;

namespace Modules.Organization.Application.Queries.GetListEmployee
{
    /// <summary>
    /// Employees, paged. A caller with the permission in some units only sees the employees assigned (now or before)
    /// to those units; <see cref="OrgUnitId"/> can only narrow that.
    /// </summary>
    public sealed class GetListEmployeeQuery : IRequest<PagedResult<EmployeeResult>>, IUnitScopedRequest
    {
        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 20;

        public string? Search { get; set; }

        public Guid? OrgUnitId { get; set; }

        public Guid? PositionId { get; set; }

        /// <summary>Only employees with an assignment effective on that day (Vietnam date).</summary>
        public DateTime? OnDate { get; set; }

        public EmployeeStatus? Status { get; set; }

        [JsonIgnore]
        public string ScopePermission => OrganizationAuthorizationCatalog.EmployeeView;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
