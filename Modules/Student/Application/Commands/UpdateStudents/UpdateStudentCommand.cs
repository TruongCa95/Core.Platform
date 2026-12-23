using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using MediatR;
using Modules.Student.Authorization;

namespace Modules.Student.Application.Commands.UpdateStudents
{
    public class UpdateStudentCommand : IRequest<bool>, IReferencesOrgUnits, IUnitScopedRequest
    {
        public Guid Id { get; set; }

        public string? Name { get; set; }

        public string? Grade { get; set; }

        public string? Review { get; set; }

        public bool? IsActive { get; set; }

        // Optional: when provided (even empty), the student's classroom enrolments are
        // reconciled to exactly match this list. When null, enrolments are left untouched.
        public List<Guid>? ClassroomIds { get; set; }

        public Guid? TeacherId { get; set; }

        /// <summary>The new managing unit; null keeps the current one. Moving needs the scope of both units.</summary>
        public Guid? OrgUnitId { get; set; }

        [JsonIgnore]
        public string ScopePermission => StudentAuthorizationCatalog.Update;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;

        public IEnumerable<Guid?> ReferencedOrgUnitIds() => new[] { OrgUnitId };
    }
}
