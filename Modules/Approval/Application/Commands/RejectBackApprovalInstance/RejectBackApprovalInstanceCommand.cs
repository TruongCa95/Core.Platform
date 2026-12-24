using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Approval.Application.Services;
using Modules.Approval.Authorization;

namespace Modules.Approval.Application.Commands.RejectBackApprovalInstance
{
    /// <summary>Sends a request whose apply failed back to the submitter as rejected.</summary>
    public sealed class RejectBackApprovalInstanceCommand : IRequest<ApprovalActionResult>
    {
        public Guid InstanceId { get; set; }

        public int InstanceVersion { get; set; }

        public string Reason { get; set; } = string.Empty;
    }
}
