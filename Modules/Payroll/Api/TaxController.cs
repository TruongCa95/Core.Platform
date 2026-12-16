using BuildingBlocks.Security;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Payroll.Application.Commands.DeleteTaxContractType;
using Modules.Payroll.Application.Commands.DeleteTaxRule;
using Modules.Payroll.Application.Commands.DeleteTeacherTaxProfile;
using Modules.Payroll.Application.Commands.UpsertTaxContractType;
using Modules.Payroll.Application.Commands.UpsertTaxRule;
using Modules.Payroll.Application.Commands.UpsertTeacherTaxProfile;
using Modules.Payroll.Application.Queries.GetListTeacherTaxProfile;
using Modules.Payroll.Application.Queries.GetTaxConfiguration;
using Modules.Payroll.Application.Queries.GetTaxLockedMonths;
using Modules.Payroll.Application.Queries.PreviewTax;
using Modules.Payroll.Authorization;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Api
{
    /// <summary>Tax configuration: contract types, their rules by month, and each teacher's contract type.</summary>
    [ApiController]
    [Route("api/Payroll/Tax")]
    public class TaxController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;

        public TaxController(ICommandRunner command, IQueryRunner query)
        {
            _command = command;
            _query = query;
        }

        // Contract types and their rules
        [HttpGet]
        [HasPermission(PayrollAuthorizationCatalog.TaxView)]
        public async Task<ActionResult<List<TaxContractTypeDTO>>> GetConfiguration()
        {
            var result = await _query.Send(new GetTaxConfigurationQuery());
            return Ok(result ?? new List<TaxContractTypeDTO>());
        }

        /// <summary>Months locked in Chốt công: no change may alter what applies to them.</summary>
        [HttpGet("LockedMonths")]
        [HasPermission(PayrollAuthorizationCatalog.TaxView)]
        public async Task<ActionResult<List<TaxMonthDTO>>> GetLockedMonths()
        {
            var result = await _query.Send(new GetTaxLockedMonthsQuery());
            return Ok(result ?? new List<TaxMonthDTO>());
        }

        [HttpPost("ContractTypes")]
        [HasPermission(PayrollAuthorizationCatalog.TaxManage)]
        public async Task<IActionResult> UpsertContractType([FromBody] UpsertTaxContractTypeCommand command)
        {
            var id = await _command.Send(command);
            return Ok(id);
        }

        [HttpDelete("ContractTypes/{id}")]
        [HasPermission(PayrollAuthorizationCatalog.TaxManage)]
        public async Task<IActionResult> DeleteContractType([FromRoute] Guid id)
        {
            var result = await _command.Send(new DeleteTaxContractTypeCommand(id));
            return result ? Ok(true) : NotFound();
        }

        [HttpPost("Rules")]
        [HasPermission(PayrollAuthorizationCatalog.TaxManage)]
        public async Task<IActionResult> UpsertRule([FromBody] UpsertTaxRuleCommand command)
        {
            var id = await _command.Send(command);
            return Ok(id);
        }

        [HttpDelete("Rules/{id}")]
        [HasPermission(PayrollAuthorizationCatalog.TaxManage)]
        public async Task<IActionResult> DeleteRule([FromRoute] Guid id)
        {
            var result = await _command.Send(new DeleteTaxRuleCommand(id));
            return result ? Ok(true) : NotFound();
        }

        /// <summary>Tax of a sample income under a rule that is being edited (same arithmetic as the payroll).</summary>
        [HttpPost("Preview")]
        [HasPermission(PayrollAuthorizationCatalog.TaxView)]
        public async Task<ActionResult<TaxPreviewResultDTO>> Preview([FromBody] PreviewTaxQuery query)
        {
            var result = await _query.Send(query);
            return Ok(result);
        }

        // Teachers' contract types
        [HttpGet("Profiles")]
        [HasPermission(PayrollAuthorizationCatalog.TaxView)]
        public async Task<ActionResult<List<TeacherTaxProfileDTO>>> GetProfiles()
        {
            var result = await _query.Send(new GetListTeacherTaxProfileQuery());
            return Ok(result ?? new List<TeacherTaxProfileDTO>());
        }

        [HttpPost("Profiles")]
        [HasPermission(PayrollAuthorizationCatalog.TaxProfileManage)]
        public async Task<IActionResult> UpsertProfile([FromBody] UpsertTeacherTaxProfileCommand command)
        {
            var id = await _command.Send(command);
            return Ok(id);
        }

        [HttpDelete("Profiles/{id}")]
        [HasPermission(PayrollAuthorizationCatalog.TaxProfileManage)]
        public async Task<IActionResult> DeleteProfile([FromRoute] Guid id)
        {
            var result = await _command.Send(new DeleteTeacherTaxProfileCommand(id));
            return result ? Ok(true) : NotFound();
        }
    }
}
