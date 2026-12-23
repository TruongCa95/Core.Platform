using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Student.Authorization;

namespace Modules.Student.Application.Commands.DeleteStudent
{
    public class DeleteStudentByIdCommand : IRequest<bool>, IUnitScopedRequest
    {
        public Guid Id { get; set; }

        [JsonIgnore]
        public string ScopePermission => StudentAuthorizationCatalog.Delete;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
