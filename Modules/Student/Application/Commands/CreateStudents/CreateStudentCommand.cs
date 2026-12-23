using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using MediatR;
using Modules.Student.Authorization;

namespace Modules.Student.Application.Commands.CreateStudents
{
    public class CreateStudentCommand : IRequest<Guid>, IReferencesOrgUnits, IUnitScopedRequest
    {
        public string Name { get; set; } = string.Empty;

        public string Grade { get; set; } = string.Empty;

        public string Review {  get; set; } = string.Empty;

        public bool? IsActive { get; set; } = true;

        public List<Guid> ClassroomIds { get; set; } = new List<Guid>();

        public Guid? TeacherId { get; set; }

        /// <summary>The unit that manages the student; must be in the caller's scope.</summary>
        public Guid? OrgUnitId { get; set; }

        [JsonIgnore]
        public string ScopePermission => StudentAuthorizationCatalog.Create;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;

        public IEnumerable<Guid?> ReferencedOrgUnitIds() => new[] { OrgUnitId };
    }
}
