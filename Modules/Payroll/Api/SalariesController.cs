using Modules.Payroll.Authorization;
using BuildingBlocks.Security;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Payroll.Application.Commands.CreateBaseSalary;
using Modules.Payroll.Application.Commands.DeleteSalary;
using Modules.Payroll.Application.Commands.UpsertSalary;
using Modules.Payroll.Application.Queries.GetListSalary;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Api
{
    [ApiController]
    [Route("api/TimeSheets")]
    public class SalariesController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;

        public SalariesController(ICommandRunner command, IQueryRunner query)
        {
            _command = command;
            _query = query;
        }

        [HttpPost("Salary")]
        [HasPermission(PayrollAuthorizationCatalog.SalaryRateManage)]
        public async Task<IActionResult> CreateSalary([FromBody] CreateBaseSalaryCommand command)
        {
            var id = await _command.Send(command);
            return Ok(id);
        }

        [HttpGet("Salaries")]
        [HasPermission(PayrollAuthorizationCatalog.SalaryRateView)]
        public async Task<IActionResult> GetSalaries()
        {
            var result = await _query.Send(new GetListSalaryQuery());
            return Ok(result ?? new List<SalaryDTO>());
        }

        [HttpPost("Salaries")]
        [HasPermission(PayrollAuthorizationCatalog.SalaryRateManage)]
        public async Task<IActionResult> UpsertSalary([FromBody] UpsertSalaryCommand command)
        {
            var id = await _command.Send(command);
            return Ok(id);
        }

        [HttpDelete("Salaries/{id}")]
        [HasPermission(PayrollAuthorizationCatalog.SalaryRateManage)]
        public async Task<IActionResult> DeleteSalary([FromRoute] Guid id)
        {
            var result = await _command.Send(new DeleteSalaryCommand(id));
            return result ? Ok(true) : NotFound();
        }
    }
}
