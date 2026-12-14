using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Payroll.Application.Commands.DeleteKPICriteria;
using Modules.Payroll.Application.Commands.DeleteKPIScale;
using Modules.Payroll.Application.Commands.DeleteTeacherClassMonthlyKPI;
using Modules.Payroll.Application.Commands.UpsertKPICriteria;
using Modules.Payroll.Application.Commands.UpsertKPIScale;
using Modules.Payroll.Application.Commands.UpsertTeacherClassMonthlyKPI;
using Modules.Payroll.Application.Queries.GetListKPICriteria;
using Modules.Payroll.Application.Queries.GetListKPIScale;
using Modules.Payroll.Application.Queries.GetListTeacherClassMonthlyKPI;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Api
{
    [ApiController]
    [Route("api/TimeSheets/KPI")]
    public class KpiController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;

        public KpiController(ICommandRunner command, IQueryRunner query)
        {
            _command = command;
            _query = query;
        }

        // Monthly KPI evaluation per classroom
        [HttpGet]
        public async Task<ActionResult<List<TeacherClassMonthlyKPIDTO>>> GetMonthlyKPIs(
            [FromQuery] Guid? classroomId,
            [FromQuery] int? year,
            [FromQuery] int? month)
        {
            var result = await _query.Send(new GetListTeacherClassMonthlyKPIQuery
            {
                ClassroomId = classroomId,
                Year = year,
                Month = month
            });
            return Ok(result ?? new List<TeacherClassMonthlyKPIDTO>());
        }

        [HttpPost]
        public async Task<IActionResult> UpsertMonthlyKPI([FromBody] UpsertTeacherClassMonthlyKPICommand command)
        {
            var id = await _command.Send(command);
            if (id == Guid.Empty)
            {
                return BadRequest("Chỉ được đánh giá KPI cho các lớp học có trạng thái Hoạt động.");
            }
            return Ok(id);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMonthlyKPI([FromRoute] Guid id)
        {
            var result = await _command.Send(new DeleteTeacherClassMonthlyKPICommand { Id = id });
            return result ? Ok(true) : NotFound();
        }

        // KPI criteria
        [HttpGet("Criteria")]
        public async Task<IActionResult> GetKPICriteria()
        {
            var result = await _query.Send(new GetListKPICriteriaQuery());
            return Ok(result ?? new List<KPICriteriaDTO>());
        }

        [HttpPost("Criteria")]
        public async Task<IActionResult> UpsertKPICriteria([FromBody] UpsertKPICriteriaCommand command)
        {
            var id = await _command.Send(command);
            return Ok(id);
        }

        [HttpDelete("Criteria/{id}")]
        public async Task<IActionResult> DeleteKPICriteria([FromRoute] Guid id)
        {
            var result = await _command.Send(new DeleteKPICriteriaCommand(id));
            return result ? Ok(true) : NotFound();
        }

        // KPI scales
        [HttpGet("Scales")]
        public async Task<IActionResult> GetKPIScales()
        {
            var result = await _query.Send(new GetListKPIScaleQuery());
            return Ok(result ?? new List<KPIScaleDTO>());
        }

        [HttpPost("Scales")]
        public async Task<IActionResult> UpsertKPIScale([FromBody] UpsertKPIScaleCommand command)
        {
            var id = await _command.Send(command);
            return Ok(id);
        }

        [HttpDelete("Scales/{id}")]
        public async Task<IActionResult> DeleteKPIScale([FromRoute] Guid id)
        {
            var result = await _command.Send(new DeleteKPIScaleCommand(id));
            return result ? Ok(true) : NotFound();
        }
    }
}
