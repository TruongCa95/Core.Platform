using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Classroom.Authorization;

namespace Modules.Classroom.Application.Commands.DeleteClassroom
{
    public class DeleteClassroomByIdCommand : IRequest<bool>, IUnitScopedRequest
    {
        public Guid Id { get; set; }

        [JsonIgnore]
        public string ScopePermission => ClassroomAuthorizationCatalog.Delete;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
