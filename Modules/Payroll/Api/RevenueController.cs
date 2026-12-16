using BuildingBlocks.Security;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Payroll.Application.Commands.DeleteRevenueEntry;
using Modules.Payroll.Application.Commands.UpsertRevenueEntry;
using Modules.Payroll.Application.Queries.GetListRevenueEntry;
using Modules.Payroll.Application.Queries.GetRevenueReport;
using Modules.Payroll.Authorization;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Api
{
    /// <summary>Revenue entered by accounting, and the revenue report against payroll cost.</summary>
    [ApiController]
    [Route("api/Payroll/Revenue")]
    public class RevenueController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;

        public RevenueController(ICommandRunner command, IQueryRunner query)
        {
            _command = command;
            _query = query;
        }

        [HttpGet("Report")]
        [HasPermission(PayrollAuthorizationCatalog.RevenueView)]
        public async Task<ActionResult<RevenueReportDTO>> GetReport([FromQuery] int year)
        {
            var result = await _query.Send(new GetRevenueReportQuery { Year = year });
            return Ok(result);
        }

        [HttpGet("Entries")]
        [HasPermission(PayrollAuthorizationCatalog.RevenueView)]
        public async Task<ActionResult<List<RevenueEntryDTO>>> GetEntries([FromQuery] int year, [FromQuery] int? month)
        {
            var result = await _query.Send(new GetListRevenueEntryQuery { Year = year, Month = month });
            return Ok(result ?? new List<RevenueEntryDTO>());
        }

        [HttpPost("Entries")]
        [HasPermission(PayrollAuthorizationCatalog.RevenueManage)]
        public async Task<IActionResult> UpsertEntry([FromBody] UpsertRevenueEntryCommand command)
        {
            var id = await _command.Send(command);
            return Ok(id);
        }

        [HttpDelete("Entries/{id}")]
        [HasPermission(PayrollAuthorizationCatalog.RevenueManage)]
        public async Task<IActionResult> DeleteEntry([FromRoute] Guid id)
        {
            var result = await _command.Send(new DeleteRevenueEntryCommand(id));
            return result ? Ok(true) : NotFound();
        }
    }
}
