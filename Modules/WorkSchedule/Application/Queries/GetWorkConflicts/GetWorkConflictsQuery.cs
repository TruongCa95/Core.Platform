using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Application.Queries.GetWorkConflicts
{
    /// <summary>The overlaps between work and teaching in a period (at most 93 days) that nobody has accepted yet, in the caller's units.</summary>
    public sealed class GetWorkConflictsQuery : IRequest<IReadOnlyList<WorkConflictResult>>, IUnitScopedRequest
    {
        public DateTime From { get; set; }

        public DateTime To { get; set; }

        public Guid? OrgUnitId { get; set; }

        [JsonIgnore]
        public string ScopePermission => WorkScheduleAuthorizationCatalog.ConflictReview;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
