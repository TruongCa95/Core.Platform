using BuildingBlocks.Security;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.WorkSchedule.Application.Commands.ReviewWorkConflict;
using Modules.WorkSchedule.Application.Queries.GetWorkConflicts;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Api
{
    /// <summary>Work sessions that overlap teaching sessions of the same person: a warning a manager can mark as seen (HR extension, Phase 2).</summary>
    [ApiController]
    [Route("api/WorkSchedule/Conflicts")]
    public sealed class WorkConflictsController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;

        public WorkConflictsController(ICommandRunner command, IQueryRunner query)
        {
            _command = command;
            _query = query;
        }

        [HttpGet]
        [HasPermission(WorkScheduleAuthorizationCatalog.ConflictReview)]
        public async Task<ActionResult<IReadOnlyList<WorkConflictResult>>> GetConflicts(
            [FromQuery] DateTime from, [FromQuery] DateTime to, [FromQuery] Guid? orgUnitId = null) =>
            Ok(await _query.Send(new GetWorkConflictsQuery { From = from, To = to, OrgUnitId = orgUnitId }));

        [HttpPost("Review")]
        [HasPermission(WorkScheduleAuthorizationCatalog.ConflictReview)]
        public async Task<IActionResult> Review([FromBody] ReviewWorkConflictCommand command)
        {
            await _command.Send(command);
            return NoContent();
        }
    }
}
