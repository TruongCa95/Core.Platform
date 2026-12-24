using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Approval.Application.Services;
using Modules.Approval.Authorization;

namespace Modules.Approval.Application.Commands.AssignApprovalTask
{
    /// <summary>Assigns or reassigns a task by hand (TASK_MANAGE). Only the named person is added and told.</summary>
    public sealed class AssignApprovalTaskCommand : IRequest<ApprovalActionResult>
    {
        public Guid TaskId { get; set; }

        public int TaskVersion { get; set; }

        /// <summary>The person to get the task. Must pass the full eligibility check; never the caller.</summary>
        public Guid UserId { get; set; }

        public string Reason { get; set; } = string.Empty;
    }
}
