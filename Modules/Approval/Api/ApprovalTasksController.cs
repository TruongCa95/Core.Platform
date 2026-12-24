using BuildingBlocks.Models;
using BuildingBlocks.Security;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Approval.Application.Commands.ApproveApprovalTask;
using Modules.Approval.Application.Commands.AssignApprovalTask;
using Modules.Approval.Application.Commands.CancelApprovalInstance;
using Modules.Approval.Application.Commands.RejectApprovalTask;
using Modules.Approval.Application.Commands.RejectBackApprovalInstance;
using Modules.Approval.Application.Commands.RetryApprovalApply;
using Modules.Approval.Application.Commands.SetApprovalInstanceUnits;
using Modules.Approval.Application.Queries.GetApprovalInstance;
using Modules.Approval.Application.Queries.GetListApprovalAssignee;
using Modules.Approval.Application.Queries.GetListMyApprovalTask;
using Modules.Approval.Application.Services;
using Modules.Approval.Authorization;

namespace Modules.Approval.Api
{
    /// <summary>The approver's inbox and the actions on tasks and requests. Ids in the route override ids in the body.</summary>
    [ApiController]
    [Route("api/Approval")]
    public sealed class ApprovalTasksController : ControllerBase
    {
        private readonly IQueryRunner _query;
        private readonly ICommandRunner _command;

        public ApprovalTasksController(IQueryRunner query, ICommandRunner command)
        {
            _query = query;
            _command = command;
        }

        [HttpGet("Tasks/Mine")]
        [HasPermission(ApprovalAuthorizationCatalog.TaskAct)]
        public async Task<ActionResult<PagedResult<GetListMyApprovalTaskQueryResult>>> GetMine([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? processType = null) =>
            Ok(await _query.Send(new GetListMyApprovalTaskQuery { Page = page, PageSize = pageSize, ProcessType = processType }));

        [HttpGet("Instances/{instanceId:guid}")]
        [HasPermission(ApprovalAuthorizationCatalog.TaskAct)]
        public async Task<ActionResult<GetApprovalInstanceQueryResult>> GetInstance(Guid instanceId) =>
            Ok(await _query.Send(new GetApprovalInstanceQuery { InstanceId = instanceId }));

        [HttpPost("Tasks/{taskId:guid}/Approve")]
        [HasPermission(ApprovalAuthorizationCatalog.TaskAct)]
        public async Task<ActionResult<ApprovalActionResult>> Approve(Guid taskId, [FromBody] ApproveApprovalTaskCommand command)
        {
            command.TaskId = taskId;
            return Ok(await _command.Send(command));
        }

        [HttpPost("Tasks/{taskId:guid}/Reject")]
        [HasPermission(ApprovalAuthorizationCatalog.TaskAct)]
        public async Task<ActionResult<ApprovalActionResult>> Reject(Guid taskId, [FromBody] RejectApprovalTaskCommand command)
        {
            command.TaskId = taskId;
            return Ok(await _command.Send(command));
        }

        [HttpPost("Tasks/{taskId:guid}/Assign")]
        [HasPermission(ApprovalAuthorizationCatalog.TaskManage)]
        public async Task<ActionResult<ApprovalActionResult>> Assign(Guid taskId, [FromBody] AssignApprovalTaskCommand command)
        {
            command.TaskId = taskId;
            return Ok(await _command.Send(command));
        }

        [HttpGet("Instances/{instanceId:guid}/EligibleAssignees")]
        [HasPermission(ApprovalAuthorizationCatalog.TaskManage)]
        public async Task<ActionResult<IReadOnlyList<ApprovalUserResult>>> GetEligibleAssignees(Guid instanceId) =>
            Ok(await _query.Send(new GetListApprovalAssigneeQuery { InstanceId = instanceId }));

        [HttpPut("Instances/{instanceId:guid}/Units")]
        [HasPermission(ApprovalAuthorizationCatalog.TaskManage)]
        public async Task<ActionResult<ApprovalActionResult>> SetUnits(Guid instanceId, [FromBody] SetApprovalInstanceUnitsCommand command)
        {
            command.InstanceId = instanceId;
            return Ok(await _command.Send(command));
        }

        [HttpPost("Instances/{instanceId:guid}/RetryApply")]
        [HasPermission(ApprovalAuthorizationCatalog.TaskManage)]
        public async Task<ActionResult<ApprovalActionResult>> RetryApply(Guid instanceId, [FromBody] RetryApprovalApplyCommand command)
        {
            command.InstanceId = instanceId;
            return Ok(await _command.Send(command));
        }

        [HttpPost("Instances/{instanceId:guid}/RejectBack")]
        [HasPermission(ApprovalAuthorizationCatalog.TaskManage)]
        public async Task<ActionResult<ApprovalActionResult>> RejectBack(Guid instanceId, [FromBody] RejectBackApprovalInstanceCommand command)
        {
            command.InstanceId = instanceId;
            return Ok(await _command.Send(command));
        }

        [HttpPost("Instances/{instanceId:guid}/Cancel")]
        [HasPermission(ApprovalAuthorizationCatalog.TaskManage)]
        public async Task<ActionResult<ApprovalActionResult>> Cancel(Guid instanceId, [FromBody] CancelApprovalInstanceCommand command)
        {
            command.InstanceId = instanceId;
            return Ok(await _command.Send(command));
        }
    }
}
