using BuildingBlocks.Security;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Payroll.Application.Commands.ApprovePayroll;
using Modules.Payroll.Application.Commands.MarkPayrollPaid;
using Modules.Payroll.Application.Commands.RevokePayrollApproval;
using Modules.Payroll.Application.Commands.UndoPayrollPaid;
using Modules.Payroll.Application.Queries.GetPayrollReport;
using Modules.Payroll.Authorization;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Api
{
    /// <summary>Payroll report and payment flow: a finalized month is approved, then marked as paid.</summary>
    [ApiController]
    [Route("api/Payroll/Payments")]
    public class PayrollPaymentsController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;

        public PayrollPaymentsController(ICommandRunner command, IQueryRunner query)
        {
            _command = command;
            _query = query;
        }

        [HttpGet]
        [HasPermission(PayrollAuthorizationCatalog.PaymentView)]
        public async Task<ActionResult<PayrollReportDTO>> GetReport([FromQuery] int year, [FromQuery] int month)
        {
            var result = await _query.Send(new GetPayrollReportQuery { Year = year, Month = month });
            return Ok(result);
        }

        [HttpPost("Approve")]
        [HasPermission(PayrollAuthorizationCatalog.PaymentApprove)]
        public async Task<ActionResult<PayrollActionResultDTO>> Approve([FromBody] ApprovePayrollCommand command)
        {
            var result = await _command.Send(command);
            return Ok(result);
        }

        [HttpPost("RevokeApproval")]
        [HasPermission(PayrollAuthorizationCatalog.PaymentApprove)]
        public async Task<IActionResult> RevokeApproval([FromBody] RevokePayrollApprovalCommand command)
        {
            var result = await _command.Send(command);
            return result ? Ok(true) : NotFound();
        }

        [HttpPost("MarkPaid")]
        [HasPermission(PayrollAuthorizationCatalog.PaymentMarkPaid)]
        public async Task<ActionResult<PayrollActionResultDTO>> MarkPaid([FromBody] MarkPayrollPaidCommand command)
        {
            var result = await _command.Send(command);
            return Ok(result);
        }

        [HttpPost("UndoPaid")]
        [HasPermission(PayrollAuthorizationCatalog.PaymentMarkPaid)]
        public async Task<IActionResult> UndoPaid([FromBody] UndoPayrollPaidCommand command)
        {
            var result = await _command.Send(command);
            return result ? Ok(true) : NotFound();
        }
    }
}
