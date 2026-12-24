using BuildingBlocks.Models;
using BuildingBlocks.Security;
using Domain.Enums;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Approval.Application.Queries.GetApprovalInstance;
using Modules.Approval.Application.Queries.GetListApprovalMonitor;
using Modules.Approval.Application.Queries.GetListApprovalShadowRun;
using Modules.Approval.Authorization;

namespace Modules.Approval.Api
{
    /// <summary>Read-only view of every request in the caller's scope.</summary>
    [ApiController]
    [Route("api/Approval/Monitor")]
    public sealed class ApprovalMonitorController : ControllerBase
    {
        private readonly IQueryRunner _query;

        public ApprovalMonitorController(IQueryRunner query) => _query = query;

        [HttpGet]
        [HasPermission(ApprovalAuthorizationCatalog.MonitorView)]
        public async Task<ActionResult<PagedResult<GetListApprovalMonitorQueryResult>>> Get(
            [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? processType = null,
            [FromQuery] ApprovalInstanceStatus? status = null, [FromQuery] int? year = null, [FromQuery] int? month = null) =>
            Ok(await _query.Send(new GetListApprovalMonitorQuery { Page = page, PageSize = pageSize, ProcessType = processType, Status = status, Year = year, Month = month }));

        /// <summary>What Shadow mode recorded: who would have received level 1 (or why nobody), per submission that took the legacy path.</summary>
        [HttpGet("ShadowRuns")]
        [HasPermission(ApprovalAuthorizationCatalog.MonitorView)]
        public async Task<ActionResult<PagedResult<GetListApprovalShadowRunQueryResult>>> GetShadowRuns(
            [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? processType = null, [FromQuery] int? year = null, [FromQuery] int? month = null) =>
            Ok(await _query.Send(new GetListApprovalShadowRunQuery { Page = page, PageSize = pageSize, ProcessType = processType, Year = year, Month = month }));

        [HttpGet("{instanceId:guid}")]
        [HasPermission(ApprovalAuthorizationCatalog.MonitorView)]
        public async Task<ActionResult<GetApprovalInstanceQueryResult>> GetInstance(Guid instanceId) =>
            Ok(await _query.Send(new GetApprovalInstanceQuery { InstanceId = instanceId, ViaMonitor = true }));
    }
}
