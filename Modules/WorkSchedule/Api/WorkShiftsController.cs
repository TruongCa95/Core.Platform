using BuildingBlocks.Security;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.WorkSchedule.Application.Commands.SaveWorkShift;
using Modules.WorkSchedule.Application.Queries.GetListWorkShift;
using Modules.WorkSchedule.Application.Queries.GetWorkTimeZones;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Api
{
    /// <summary>Named shifts of the tenant (HR extension, Phase 2).</summary>
    [ApiController]
    [Route("api/WorkSchedule/Shifts")]
    public sealed class WorkShiftsController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;

        public WorkShiftsController(ICommandRunner command, IQueryRunner query)
        {
            _command = command;
            _query = query;
        }

        [HttpGet]
        [HasPermission(WorkScheduleAuthorizationCatalog.ShiftView)]
        public async Task<ActionResult<List<WorkShiftResult>>> GetShifts([FromQuery] DateTime? onDate = null, [FromQuery] bool includeInactive = false) =>
            Ok(await _query.Send(new GetListWorkShiftQuery { OnDate = onDate, IncludeInactive = includeInactive }));

        [HttpGet("TimeZones")]
        [HasPermission(WorkScheduleAuthorizationCatalog.ShiftView)]
        public async Task<ActionResult<List<WorkTimeZoneResult>>> GetTimeZones() => Ok(await _query.Send(new GetWorkTimeZonesQuery()));

        [HttpPost]
        [HasPermission(WorkScheduleAuthorizationCatalog.ShiftManage)]
        public async Task<ActionResult<Guid>> CreateShift([FromBody] SaveWorkShiftCommand command)
        {
            command.Id = null;
            return Ok(await _command.Send(command));
        }

        [HttpPut("{id:guid}")]
        [HasPermission(WorkScheduleAuthorizationCatalog.ShiftManage)]
        public async Task<ActionResult<Guid>> UpdateShift([FromRoute] Guid id, [FromBody] SaveWorkShiftCommand command)
        {
            command.Id = id;
            return Ok(await _command.Send(command));
        }
    }
}
