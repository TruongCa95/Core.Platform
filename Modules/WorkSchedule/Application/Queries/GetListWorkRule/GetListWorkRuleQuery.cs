using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Models;
using MediatR;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Application.Queries.GetListWorkRule
{
    /// <summary>
    /// Weekly rules, paged, of the units in the caller's scope. By default only rules that still apply (not ended before
    /// today); <see cref="ActiveOn"/> asks about one day, <see cref="IncludeEnded"/> adds the finished ones.
    /// </summary>
    public sealed class GetListWorkRuleQuery : IRequest<PagedResult<WorkRuleResult>>, IUnitScopedRequest
    {
        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 20;

        public Guid? EmployeeId { get; set; }

        /// <summary>A unit; its sub-units are included.</summary>
        public Guid? OrgUnitId { get; set; }

        public DateTime? ActiveOn { get; set; }

        public bool IncludeEnded { get; set; }

        [JsonIgnore]
        public string ScopePermission => WorkScheduleAuthorizationCatalog.ScheduleView;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
