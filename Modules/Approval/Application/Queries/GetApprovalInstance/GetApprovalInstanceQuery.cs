using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Approval.Authorization;

namespace Modules.Approval.Application.Queries.GetApprovalInstance
{
    /// <summary>One request with its levels, candidates, units and history. Read under TASK_ACT (own tasks) or, with <see cref="ViaMonitor"/>, under MONITOR_VIEW.</summary>
    public sealed class GetApprovalInstanceQuery : IRequest<GetApprovalInstanceQueryResult>, IUnitScopedRequest
    {
        public Guid InstanceId { get; set; }

        [JsonIgnore]
        public bool ViaMonitor { get; set; }

        [JsonIgnore]
        public string ScopePermission => ViaMonitor ? ApprovalAuthorizationCatalog.MonitorView : ApprovalAuthorizationCatalog.TaskAct;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
