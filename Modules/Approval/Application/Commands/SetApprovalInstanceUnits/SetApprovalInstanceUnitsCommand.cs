using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Approval.Application.Services;
using Modules.Approval.Authorization;

namespace Modules.Approval.Application.Commands.SetApprovalInstanceUnits
{
    /// <summary>Sets the involved units of a request by hand (manual resolution) and resolves the open task again.</summary>
    public sealed class SetApprovalInstanceUnitsCommand : IRequest<ApprovalActionResult>
    {
        public Guid InstanceId { get; set; }

        /// <summary>The instance version the client saw.</summary>
        public int InstanceVersion { get; set; }

        public List<Guid> OrgUnitIds { get; set; } = new();

        public string Reason { get; set; } = string.Empty;
    }
}
