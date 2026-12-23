using BuildingBlocks.Security;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.WorkSchedule.Application.Commands.CancelWorkOccurrence;
using Modules.WorkSchedule.Application.Commands.ChangeWorkOccurrence;
using Modules.WorkSchedule.Application.Commands.CreateWorkEntry;
using Modules.WorkSchedule.Application.Commands.SubstituteWorkOccurrence;
using Modules.WorkSchedule.Application.Queries.GetMyWorkSchedule;
using Modules.WorkSchedule.Application.Queries.GetWorkSchedule;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Api
{
    /// <summary>The computed schedule (days, weeks, months), one-off shifts, and exceptions to single sessions (HR extension, Phase 2).</summary>
    [ApiController]
    [Route("api/WorkSchedule")]
    public sealed class WorkOccurrencesController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;

        public WorkOccurrencesController(ICommandRunner command, IQueryRunner query)
        {
            _command = command;
            _query = query;
        }

        /// <summary>Sessions that start from <c>from</c> to <c>to</c> (at most 93 days).</summary>
        [HttpGet("Occurrences")]
        [HasPermission(WorkScheduleAuthorizationCatalog.ScheduleView)]
        public async Task<ActionResult<IReadOnlyList<WorkOccurrenceResult>>> GetOccurrences(
            [FromQuery] DateTime from, [FromQuery] DateTime to, [FromQuery] Guid? employeeId = null, [FromQuery] Guid? orgUnitId = null) =>
            Ok(await _query.Send(new GetWorkScheduleQuery { From = from, To = to, EmployeeId = employeeId, OrgUnitId = orgUnitId }));

        /// <summary>The caller's own schedule.</summary>
        [HttpGet("My")]
        [HasPermission(WorkScheduleAuthorizationCatalog.MyView)]
        public async Task<ActionResult<IReadOnlyList<WorkOccurrenceResult>>> GetMine([FromQuery] DateTime from, [FromQuery] DateTime to) =>
            Ok(await _query.Send(new GetMyWorkScheduleQuery { From = from, To = to }));

        /// <summary>Adds a one-off shift; returns its <c>sourceKey</c>.</summary>
        [HttpPost("Entries")]
        [HasPermission(WorkScheduleAuthorizationCatalog.ScheduleManage)]
        public async Task<ActionResult<string>> CreateEntry([FromBody] CreateWorkEntryCommand command) => Ok(await _command.Send(command));

        [HttpPost("Occurrences/Cancel")]
        [HasPermission(WorkScheduleAuthorizationCatalog.ScheduleManage)]
        public async Task<IActionResult> Cancel([FromBody] CancelWorkOccurrenceCommand command)
        {
            await _command.Send(command);
            return NoContent();
        }

        [HttpPost("Occurrences/Change")]
        [HasPermission(WorkScheduleAuthorizationCatalog.ScheduleManage)]
        public async Task<IActionResult> Change([FromBody] ChangeWorkOccurrenceCommand command)
        {
            await _command.Send(command);
            return NoContent();
        }

        [HttpPost("Occurrences/Substitute")]
        [HasPermission(WorkScheduleAuthorizationCatalog.ScheduleManage)]
        public async Task<IActionResult> Substitute([FromBody] SubstituteWorkOccurrenceCommand command)
        {
            await _command.Send(command);
            return NoContent();
        }
    }
}
