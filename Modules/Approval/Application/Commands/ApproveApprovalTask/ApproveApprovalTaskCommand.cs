using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Approval.Application.Services;
using Modules.Approval.Authorization;

namespace Modules.Approval.Application.Commands.ApproveApprovalTask
{
    /// <summary>Approves a task the caller is a current candidate of. Unit-scoped so a holder of TASK_ACT in a unit may use it.</summary>
    public sealed class ApproveApprovalTaskCommand : IRequest<ApprovalActionResult>, IUnitScopedRequest
    {
        public Guid TaskId { get; set; }

        /// <summary>The task version the client saw; a stale one gets 409.</summary>
        public int TaskVersion { get; set; }

        /// <summary>Client-made key (at most 40 characters); a retry with the same key returns the first result.</summary>
        public string IdempotencyKey { get; set; } = string.Empty;

        [JsonIgnore]
        public string ScopePermission => ApprovalAuthorizationCatalog.TaskAct;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
