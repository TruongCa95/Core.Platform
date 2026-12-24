using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using Domain.Enums;
using MediatR;
using Modules.Approval.Authorization;

namespace Modules.Approval.Application.Queries.GetListApprovalMonitor
{
    /// <summary>All requests in the caller's MONITOR_VIEW scope (every involved unit in scope; a request with no unit only for a tenant-wide holder).</summary>
    public sealed class GetListApprovalMonitorQuery : IRequest<BuildingBlocks.Models.PagedResult<GetListApprovalMonitorQueryResult>>, IUnitScopedRequest
    {
        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 20;

        public string? ProcessType { get; set; }

        public ApprovalInstanceStatus? Status { get; set; }

        public int? Year { get; set; }

        public int? Month { get; set; }

        [JsonIgnore]
        public string ScopePermission => ApprovalAuthorizationCatalog.MonitorView;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
