using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Approval.Application.Services;
using Modules.Approval.Authorization;

namespace Modules.Approval.Application.Commands.RetryApprovalApply
{
    /// <summary>Tries to apply the business change of a fully approved request again.</summary>
    public sealed class RetryApprovalApplyCommand : IRequest<ApprovalActionResult>
    {
        public Guid InstanceId { get; set; }

        public int InstanceVersion { get; set; }
    }
}
