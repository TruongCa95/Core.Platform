using BuildingBlocks.Models;
using BuildingBlocks.Security;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Audit.Application.Queries.GetAuditEntries;
using Modules.Audit.Application.Queries.GetAuditModules;
using Modules.Audit.Authorization;

namespace Modules.Audit.Api
{
    /// <summary>The change log of every module. Read only: lines are written by the modules through IAuditTrail.</summary>
    [ApiController]
    [Route("api/Audit")]
    public sealed class AuditController : ControllerBase
    {
        private readonly IQueryRunner _query;

        public AuditController(IQueryRunner query) => _query = query;

        [HttpGet("Entries")]
        [HasPermission(AuditAuthorizationCatalog.View)]
        public async Task<ActionResult<PagedResult<AuditEntryResult>>> GetEntries(
            [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? module = null, [FromQuery] string? entityType = null,
            [FromQuery] string? entityKey = null, [FromQuery] Guid? actorUserId = null, [FromQuery] Guid? employeeId = null, [FromQuery] Guid? orgUnitId = null,
            [FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null) =>
            Ok(await _query.Send(new GetAuditEntriesQuery
            {
                Page = page, PageSize = pageSize, Module = module, EntityType = entityType, EntityKey = entityKey, ActorUserId = actorUserId,
                EmployeeId = employeeId, OrgUnitId = orgUnitId, From = from, To = to
            }));

        [HttpGet("Modules")]
        [HasPermission(AuditAuthorizationCatalog.View)]
        public async Task<ActionResult<IReadOnlyList<string>>> GetModules() => Ok(await _query.Send(new GetAuditModulesQuery()));
    }
}
