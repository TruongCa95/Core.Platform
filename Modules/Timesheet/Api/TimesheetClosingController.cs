using BuildingBlocks.Security;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modules.Timesheet.Application.Commands.FinalizeTimesheetMonth;
using Modules.Timesheet.Application.Commands.ReopenTimesheetMonth;
using Modules.Timesheet.Application.Commands.SetTimesheetPeriodLock;
using Modules.Timesheet.Application.Commands.SubmitTimesheetMonth;
using Modules.Timesheet.Application.Commands.SubmitTimesheetMonthOnBehalf;
using Modules.Timesheet.Application.Queries.GetListMonthClosingStatus;
using Modules.Timesheet.Application.Queries.GetListTimesheetSubmission;
using Modules.Timesheet.Application.Queries.GetMonthClosingStatus;
using Modules.Timesheet.Authorization;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Api
{
    /// <summary>
    /// Month closing: the admin sets the closing date, teachers review and submit their month, the admin finalizes or
    /// reopens it.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("api/TimesheetClosing")]
    public class TimesheetClosingController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;

        public TimesheetClosingController(ICommandRunner command, IQueryRunner query)
        {
            _command = command;
            _query = query;
        }

        /// <summary>Whether the month is locked and what the caller may do with it.</summary>
        [HttpGet("status")]
        [HasPermission(TimesheetAuthorizationCatalog.ClosingView)]
        public async Task<ActionResult<MonthStatusDto>> GetStatus([FromQuery] int year, [FromQuery] int month)
        {
            var result = await _query.Send(new GetMonthClosingStatusQuery { Year = year, Month = month });
            return Ok(result);
        }

        /// <summary>
        /// <see cref="GetStatus"/> for several months in one call (each month once, in the order asked):
        /// <c>?months=2025-6,2025-7</c>, at most <see cref="GetListMonthClosingStatusQuery.MaxMonths"/>.
        /// </summary>
        [HttpGet("statuses")]
        [HasPermission(TimesheetAuthorizationCatalog.ClosingView)]
        public async Task<ActionResult<List<MonthStatusDto>>> GetStatuses([FromQuery] string? months)
        {
            var result = await _query.Send(new GetListMonthClosingStatusQuery { Months = months });
            return Ok(result);
        }

        /// <summary>Admin: every teacher with their submission state for the month.</summary>
        [HttpGet("submissions")]
        [HasPermission(TimesheetAuthorizationCatalog.SubmissionView)]
        public async Task<ActionResult<List<SubmissionRowDto>>> GetSubmissions([FromQuery] int year, [FromQuery] int month)
        {
            var result = await _query.Send(new GetListTimesheetSubmissionQuery { Year = year, Month = month });
            return Ok(result ?? new List<SubmissionRowDto>());
        }

        /// <summary>Admin: set (or clear, with a null lockAt) the closing date of the month.</summary>
        [HttpPut("period")]
        [HasPermission(TimesheetAuthorizationCatalog.PeriodLock)]
        public async Task<ActionResult<MonthStatusDto>> SetLock([FromBody] SetTimesheetPeriodLockCommand command)
        {
            var result = await _command.Send(command);
            return Ok(result);
        }

        /// <summary>Teacher: hand the reviewed month to the admin.</summary>
        [HttpPost("submit")]
        [HasPermission(TimesheetAuthorizationCatalog.Submit)]
        public async Task<IActionResult> Submit([FromBody] SubmitTimesheetMonthCommand command)
        {
            var result = await _command.Send(command);
            return Ok(result);
        }

        /// <summary>Someone with the permission: submit a teacher's month into the approval flow on their behalf (only while the flow is enforced).</summary>
        [HttpPost("submit-on-behalf")]
        [HasPermission(TimesheetAuthorizationCatalog.SubmitOnBehalf)]
        public async Task<IActionResult> SubmitOnBehalf([FromBody] SubmitTimesheetMonthOnBehalfCommand command)
        {
            var result = await _command.Send(command);
            return Ok(result);
        }

        /// <summary>Admin: close the month for a teacher ("chốt công").</summary>
        [HttpPost("finalize")]
        [HasPermission(TimesheetAuthorizationCatalog.Finalize)]
        public async Task<IActionResult> Finalize([FromBody] FinalizeTimesheetMonthCommand command)
        {
            var result = await _command.Send(command);
            return Ok(result);
        }

        /// <summary>Admin: let a teacher edit a locked month again.</summary>
        [HttpPost("reopen")]
        [HasPermission(TimesheetAuthorizationCatalog.Reopen)]
        public async Task<IActionResult> Reopen([FromBody] ReopenTimesheetMonthCommand command)
        {
            var result = await _command.Send(command);
            return Ok(result);
        }
    }
}
