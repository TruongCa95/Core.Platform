using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Approval.Authorization;

namespace Modules.Approval.Application.Queries.GetListApprovalShadowRun
{
    /// <summary>What Shadow mode recorded (MONITOR_VIEW scope: every involved unit in scope; a run with no unit only for a tenant-wide holder).</summary>
    public sealed class GetListApprovalShadowRunQuery : IRequest<BuildingBlocks.Models.PagedResult<GetListApprovalShadowRunQueryResult>>, IUnitScopedRequest
    {
        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 20;

        public string? ProcessType { get; set; }

        public int? Year { get; set; }

        public int? Month { get; set; }

        [JsonIgnore]
        public string ScopePermission => ApprovalAuthorizationCatalog.MonitorView;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
