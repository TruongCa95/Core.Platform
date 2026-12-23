using Modules.Timesheet.Authorization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Security;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Timesheet.Application.Commands.CreateTimeSheets;
using Modules.Timesheet.Application.Commands.DeleteTimesheet;
using Modules.Timesheet.Application.Commands.UpdateTimesheet;
using Modules.Timesheet.Application.Queries.GetListTimesheet;

namespace Modules.Timesheet.Api
{
    [ApiController]
    [Route("api/TimeSheets")]
    public class TimeSheetsController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;
        private readonly IPermissionService _permissions;

        public TimeSheetsController(ICommandRunner command, IQueryRunner query, IPermissionService permissions)
        {
            _command = command;
            _query = query;
            _permissions = permissions;
        }

        [HttpPost]
        [HasPermission(TimesheetAuthorizationCatalog.Create)]
        public async Task<IActionResult> CreateTimeSheet([FromBody] CreateTimesheetCommand command)
        {
            var id = await _command.Send(command);
            return Ok(id);
        }

        [HttpGet]
        [HasPermission(TimesheetAuthorizationCatalog.View)]
        public async Task<ActionResult<PagedTimesheetResult>> GetTimeSheets(
            [FromQuery] string? month,
            [FromQuery] int? year,
            [FromQuery] Guid? teacherId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var result = await _query.Send(new GetListTimesheetQuery
            {
                Month = month,
                Year = year,
                SelectedTeacherId = teacherId,
                ViewAllScope = await _permissions.GetScopeAsync(TimesheetAuthorizationCatalog.ViewAll, cancellationToken),
                Page = page,
                PageSize = pageSize
            });
            if (result == null || !result.Results.Any())
            {
                return NotFound();
            }
            return Ok(result);
        }

        [HttpPut("{id}")]
        [HasPermission(TimesheetAuthorizationCatalog.Update)]
        public async Task<IActionResult> UpdateTimeSheet([FromRoute] Guid id, [FromBody] UpdateTimesheetCommand command)
        {
            if (command.Id == Guid.Empty)
            {
                command.Id = id;
            }

            var result = await _command.Send(command);
            return result ? Ok(true) : NotFound();
        }

        [HttpDelete("{id}")]
        [HasPermission(TimesheetAuthorizationCatalog.Delete)]
        public async Task<IActionResult> DeleteTimeSheet([FromRoute] Guid id)
        {
            var result = await _command.Send(new DeleteTimesheetByIdCommand { Id = id });
            return result ? Ok(true) : NotFound();
        }
    }
}
