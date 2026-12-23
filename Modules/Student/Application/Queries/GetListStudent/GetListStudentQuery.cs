using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Models;
using Modules.Student.Authorization;

namespace Modules.Student.Application.Queries.GetListStudent
{
    /// <summary>
    /// Students of the caller's unit scope (their managing unit), or, with <see cref="ClassroomId"/> of a class in
    /// that scope, the students enrolled in that class whatever unit manages them.
    /// </summary>
    public class GetListStudentQuery : UserContextQuery<PagedResult<GetListStudentQueryResult>>, IUnitScopedRequest
    {
        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 20;

        public string? Search { get; set; }

        public bool? IsActive { get; set; }

        public Guid? ClassroomId { get; set; }

        public Guid? OrgUnitId { get; set; }

        [JsonIgnore]
        public string ScopePermission => StudentAuthorizationCatalog.View;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
