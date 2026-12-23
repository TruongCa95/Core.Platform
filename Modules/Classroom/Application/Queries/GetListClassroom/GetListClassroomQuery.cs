using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Models;
using Domain.Enums;
using Modules.Classroom.Authorization;

namespace Modules.Classroom.Application.Queries.GetListClassroom
{
    /// <summary>Classes of the caller's unit scope; <see cref="OrgUnitId"/> can only narrow it.</summary>
    public class GetListClassroomQuery : UserContextQuery<PagedResult<GetListClassroomQueryResult>>, IUnitScopedRequest
    {
        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 20;

        public string? Search { get; set; }

        public Guid? OrgUnitId { get; set; }

        public DeliveryModeEnums? DeliveryMode { get; set; }

        [JsonIgnore]
        public string ScopePermission => ClassroomAuthorizationCatalog.View;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
