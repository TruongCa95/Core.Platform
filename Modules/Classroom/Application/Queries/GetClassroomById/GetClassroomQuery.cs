using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Classroom.Authorization;

namespace Modules.Classroom.Application.Queries.GetListClassroom
{
    /// <summary>One class; 404 when it is not in the caller's unit scope.</summary>
    public class GetClassroomQuery : IRequest<GetClassroomQueryResult>, IUnitScopedRequest
    {
        public Guid ClassrooId { get; set; }

        [JsonIgnore]
        public string ScopePermission => ClassroomAuthorizationCatalog.View;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
