using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Approval.Authorization;

namespace Modules.Approval.Application.Queries.GetListMyApprovalTask
{
    /// <summary>Open tasks the caller is a current candidate of, limited to requests whose every unit is in the caller's TASK_ACT scope.</summary>
    public sealed class GetListMyApprovalTaskQuery : IRequest<BuildingBlocks.Models.PagedResult<GetListMyApprovalTaskQueryResult>>, IUnitScopedRequest
    {
        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 20;

        public string? ProcessType { get; set; }

        [JsonIgnore]
        public string ScopePermission => ApprovalAuthorizationCatalog.TaskAct;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
