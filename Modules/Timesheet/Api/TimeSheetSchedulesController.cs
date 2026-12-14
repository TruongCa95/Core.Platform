using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Timesheet.Application.Commands.CloneWeekTimeSheetSchedule;
using Modules.Timesheet.Application.Commands.CreateTimeSheetSchedule;
using Modules.Timesheet.Application.Commands.DeleteTimeSheetSchedule;
using Modules.Timesheet.Application.Commands.UpdateTimeSheetSchedule;
using Modules.Timesheet.Application.Queries.GetListTimeSheetSchedule;

namespace Modules.Timesheet.Api
{
    [ApiController]
    [Route("api/TimeSheets/schedules")]
    public class TimeSheetSchedulesController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;

        public TimeSheetSchedulesController(ICommandRunner command, IQueryRunner query)
        {
            _command = command;
            _query = query;
        }

        [HttpGet]
        // [HasPermission("timesheet:read")]
        public async Task<ActionResult<List<GetListTimeSheetScheduleQueryResult>>> GetSchedules(
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery] Guid? teacherId,
            [FromQuery] Guid? classroomId)
        {
            var result = await _query.Send(new GetListTimeSheetScheduleQuery
            {
                FromDate = fromDate,
                ToDate = toDate,
                SelectedTeacherId = teacherId,
                ClassroomId = classroomId
            });
            return Ok(result ?? new List<GetListTimeSheetScheduleQueryResult>());
        }

        [HttpPost]
        // [HasPermission("timesheet:write")]
        public async Task<IActionResult> CreateSchedule([FromBody] CreateTimeSheetScheduleCommand command)
        {
            var id = await _command.Send(command);
            return Ok(id);
        }

        [HttpPost("clone-week")]
        // [HasPermission("timesheet:write")]
        public async Task<ActionResult<CloneWeekTimeSheetScheduleResult>> CloneWeekSchedules([FromBody] CloneWeekTimeSheetScheduleCommand command)
        {
            var result = await _command.Send(command);
            return Ok(result);
        }

        [HttpPut("{id}")]
        // [HasPermission("timesheet:write")]
        public async Task<IActionResult> UpdateSchedule([FromRoute] Guid id, [FromBody] UpdateTimeSheetScheduleCommand command)
        {
            if (command.Id == Guid.Empty)
            {
                command.Id = id;
            }
            var result = await _command.Send(command);
            return result ? Ok(true) : NotFound();
        }

        [HttpDelete("{id}")]
        // [HasPermission("timesheet:write")]
        public async Task<IActionResult> DeleteSchedule([FromRoute] Guid id)
        {
            var result = await _command.Send(new DeleteTimeSheetScheduleCommand { Id = id });
            return result ? Ok(true) : NotFound();
        }
    }
}
