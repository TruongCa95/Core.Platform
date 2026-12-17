using Modules.Payroll.Authorization;
using BuildingBlocks.Security;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Domain.Enums;
using Modules.Payroll.Application.Commands.ApproveKpiChange;
using Modules.Payroll.Application.Commands.DeleteKPICriteria;
using Modules.Payroll.Application.Commands.DeleteKPIScale;
using Modules.Payroll.Application.Commands.RejectKpiChange;
using Modules.Payroll.Application.Commands.RequestKpiChange;
using Modules.Payroll.Application.Commands.UpsertKPICriteria;
using Modules.Payroll.Application.Commands.UpsertKPIScale;
using Modules.Payroll.Application.Queries.GetKpiMonthInfo;
using Modules.Payroll.Application.Queries.GetListKpiChangeRequest;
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
        [HasPermission(PayrollAuthorizationCatalog.KpiView)]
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

        // A KPI is never set directly: a change is requested with a reason and applied when approved.
        [HttpGet("Requests")]
        [HasPermission(PayrollAuthorizationCatalog.KpiView)]
        public async Task<ActionResult<List<KpiChangeRequestDTO>>> GetKpiChangeRequests(
            [FromQuery] int year, [FromQuery] int month, [FromQuery] KpiChangeRequestStatus? status)
        {
            var result = await _query.Send(new GetListKpiChangeRequestQuery { Year = year, Month = month, Status = status });
            return Ok(result);
        }

        [HttpGet("Month")]
        [HasPermission(PayrollAuthorizationCatalog.KpiView)]
        public async Task<ActionResult<KpiMonthInfoDTO>> GetKpiMonthInfo([FromQuery] int year, [FromQuery] int month)
        {
            return Ok(await _query.Send(new GetKpiMonthInfoQuery { Year = year, Month = month }));
        }

        [HttpPost("Requests")]
        [HasPermission(PayrollAuthorizationCatalog.KpiManage)]
        public async Task<IActionResult> RequestKpiChange([FromBody] RequestKpiChangeCommand command)
        {
            var id = await _command.Send(command);
            return Ok(id);
        }

        [HttpPost("Requests/{id}/Approve")]
        [HasPermission(PayrollAuthorizationCatalog.KpiApprove)]
        public async Task<IActionResult> ApproveKpiChange([FromRoute] Guid id, [FromBody] KpiReviewBody? body)
        {
            await _command.Send(new ApproveKpiChangeCommand { Id = id, Note = body?.Note ?? string.Empty });
            return Ok(true);
        }

        [HttpPost("Requests/{id}/Reject")]
        [HasPermission(PayrollAuthorizationCatalog.KpiApprove)]
        public async Task<IActionResult> RejectKpiChange([FromRoute] Guid id, [FromBody] KpiReviewBody body)
        {
            await _command.Send(new RejectKpiChangeCommand { Id = id, Note = body.Note });
            return Ok(true);
        }

        // KPI criteria
        [HttpGet("Criteria")]
        [HasPermission(PayrollAuthorizationCatalog.KpiConfigView)]
        public async Task<IActionResult> GetKPICriteria()
        {
            var result = await _query.Send(new GetListKPICriteriaQuery());
            return Ok(result ?? new List<KPICriteriaDTO>());
        }

        [HttpPost("Criteria")]
        [HasPermission(PayrollAuthorizationCatalog.KpiConfigManage)]
        public async Task<IActionResult> UpsertKPICriteria([FromBody] UpsertKPICriteriaCommand command)
        {
            var id = await _command.Send(command);
            return Ok(id);
        }

        [HttpDelete("Criteria/{id}")]
        [HasPermission(PayrollAuthorizationCatalog.KpiConfigManage)]
        public async Task<IActionResult> DeleteKPICriteria([FromRoute] Guid id)
        {
            var result = await _command.Send(new DeleteKPICriteriaCommand(id));
            return result ? Ok(true) : NotFound();
        }

        // KPI scales
        [HttpGet("Scales")]
        [HasPermission(PayrollAuthorizationCatalog.KpiConfigView)]
        public async Task<IActionResult> GetKPIScales()
        {
            var result = await _query.Send(new GetListKPIScaleQuery());
            return Ok(result ?? new List<KPIScaleDTO>());
        }

        [HttpPost("Scales")]
        [HasPermission(PayrollAuthorizationCatalog.KpiConfigManage)]
        public async Task<IActionResult> UpsertKPIScale([FromBody] UpsertKPIScaleCommand command)
        {
            var id = await _command.Send(command);
            return Ok(id);
        }

        [HttpDelete("Scales/{id}")]
        [HasPermission(PayrollAuthorizationCatalog.KpiConfigManage)]
        public async Task<IActionResult> DeleteKPIScale([FromRoute] Guid id)
        {
            var result = await _command.Send(new DeleteKPIScaleCommand(id));
            return result ? Ok(true) : NotFound();
        }
    }
}
