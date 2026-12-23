using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Organization.Authorization;

namespace Modules.Organization.Application.Queries.GetTeachers
{
    /// <summary>
    /// Who can be given a class or a session on a day: active employees with a login and an assignment to a position the
    /// tenant marked as teaching. Teachers of every unit are listed (cross-unit teaching is allowed, D1-6), names
    /// only, with those of <see cref="OrgUnitId"/> first. Unit-scoped so a unit manager may use it.
    /// </summary>
    public sealed class GetTeachersQuery : IRequest<IReadOnlyList<TeacherResult>>, IUnitScopedRequest
    {
        public Guid? OrgUnitId { get; set; }

        /// <summary>The day (Vietnam date); today when empty.</summary>
        public DateTime? OnDate { get; set; }

        [JsonIgnore]
        public string ScopePermission => OrganizationAuthorizationCatalog.TeacherView;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
