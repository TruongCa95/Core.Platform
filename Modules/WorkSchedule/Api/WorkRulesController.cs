using BuildingBlocks.Models;
using BuildingBlocks.Security;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.WorkSchedule.Application.Commands.CreateWorkRule;
using Modules.WorkSchedule.Application.Commands.EndWorkRule;
using Modules.WorkSchedule.Application.Commands.UpdateWorkRule;
using Modules.WorkSchedule.Application.Queries.GetListWorkRule;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Api
{
    /// <summary>Weekly repeating rules of the staff (HR extension, Phase 2). Their sessions are computed, never stored.</summary>
    [ApiController]
    [Route("api/WorkSchedule/Rules")]
    public sealed class WorkRulesController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;

        public WorkRulesController(ICommandRunner command, IQueryRunner query)
        {
            _command = command;
            _query = query;
        }

        [HttpGet]
        [HasPermission(WorkScheduleAuthorizationCatalog.ScheduleView)]
        public async Task<ActionResult<PagedResult<WorkRuleResult>>> GetRules(
            [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] Guid? employeeId = null, [FromQuery] Guid? orgUnitId = null,
            [FromQuery] DateTime? activeOn = null, [FromQuery] bool includeEnded = false) =>
            Ok(await _query.Send(new GetListWorkRuleQuery
            {
                Page = page, PageSize = pageSize, EmployeeId = employeeId, OrgUnitId = orgUnitId, ActiveOn = activeOn, IncludeEnded = includeEnded
            }));

        [HttpPost]
        [HasPermission(WorkScheduleAuthorizationCatalog.ScheduleManage)]
        public async Task<ActionResult<SaveWorkRuleResult>> CreateRule([FromBody] CreateWorkRuleCommand command) => Ok(await _command.Send(command));

        /// <summary>Changes the rule from <c>applyFrom</c> on (the old rule ends the day before; a new one starts).</summary>
        [HttpPut("{id:guid}")]
        [HasPermission(WorkScheduleAuthorizationCatalog.ScheduleManage)]
        public async Task<ActionResult<SaveWorkRuleResult>> UpdateRule([FromRoute] Guid id, [FromBody] UpdateWorkRuleCommand command)
        {
            command.Id = id;
            return Ok(await _command.Send(command));
        }

        /// <summary>Ends the rule from a day on; returns the rule's new version.</summary>
        [HttpPost("{id:guid}/End")]
        [HasPermission(WorkScheduleAuthorizationCatalog.ScheduleManage)]
        public async Task<ActionResult<int>> EndRule([FromRoute] Guid id, [FromBody] EndWorkRuleCommand command)
        {
            command.Id = id;
            return Ok(await _command.Send(command));
        }
    }
}
