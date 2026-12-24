using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Approval.Application.Services;
using Modules.Approval.Authorization;

namespace Modules.Approval.Application.Commands.RejectApprovalTask
{
    /// <summary>Rejects the request at this level; the attempt ends and the business record goes back to its owner.</summary>
    public sealed class RejectApprovalTaskCommand : IRequest<ApprovalActionResult>, IUnitScopedRequest
    {
        public Guid TaskId { get; set; }

        public int TaskVersion { get; set; }

        public string IdempotencyKey { get; set; } = string.Empty;

        /// <summary>Required, at most 500 characters.</summary>
        public string Reason { get; set; } = string.Empty;

        [JsonIgnore]
        public string ScopePermission => ApprovalAuthorizationCatalog.TaskAct;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
