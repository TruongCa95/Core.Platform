using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Approval.Application.Services;
using Modules.Approval.Authorization;

namespace Modules.Approval.Application.Commands.CancelApprovalInstance
{
    /// <summary>Cancels an active request; the business record goes back to its owner.</summary>
    public sealed class CancelApprovalInstanceCommand : IRequest<ApprovalActionResult>
    {
        public Guid InstanceId { get; set; }

        public int InstanceVersion { get; set; }

        public string Reason { get; set; } = string.Empty;
    }
}
