using BuildingBlocks.Models;
using BuildingBlocks.Security;
using Domain.Enums;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Organization.Application.Commands.DeleteAssignment;
using Modules.Organization.Application.Commands.ImportTeachers;
using Modules.Organization.Application.Commands.SaveAssignment;
using Modules.Organization.Application.Commands.SaveEmployee;
using Modules.Organization.Application.Queries.GetEmployeeById;
using Modules.Organization.Application.Queries.GetListEmployee;
using Modules.Organization.Authorization;

namespace Modules.Organization.Api
{
    /// <summary>Employees of the tenant and their dated assignments to units and positions (HR extension, Phase 1).</summary>
    [ApiController]
    [Route("api/Organization/Employees")]
    public sealed class EmployeesController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;

        public EmployeesController(ICommandRunner command, IQueryRunner query)
        {
            _command = command;
            _query = query;
        }

        [HttpGet]
        [HasPermission(OrganizationAuthorizationCatalog.EmployeeView)]
        public async Task<ActionResult<PagedResult<EmployeeResult>>> GetEmployees(
            [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null,
            [FromQuery] Guid? orgUnitId = null, [FromQuery] Guid? positionId = null, [FromQuery] DateTime? onDate = null,
            [FromQuery] EmployeeStatus? status = null) =>
            Ok(await _query.Send(new GetListEmployeeQuery
            {
                Page = page, PageSize = pageSize, Search = search, OrgUnitId = orgUnitId, PositionId = positionId,
                OnDate = onDate, Status = status
            }));

        [HttpGet("{id:guid}")]
        [HasPermission(OrganizationAuthorizationCatalog.EmployeeView)]
        public async Task<ActionResult<EmployeeResult>> GetEmployee([FromRoute] Guid id) =>
            Ok(await _query.Send(new GetEmployeeByIdQuery { Id = id }));

        [HttpPost]
        [HasPermission(OrganizationAuthorizationCatalog.EmployeeManage)]
        public async Task<ActionResult<Guid>> CreateEmployee([FromBody] SaveEmployeeCommand command)
        {
            command.Id = null;
            return Ok(await _command.Send(command));
        }

        [HttpPut("{id:guid}")]
        [HasPermission(OrganizationAuthorizationCatalog.EmployeeManage)]
        public async Task<ActionResult<Guid>> UpdateEmployee([FromRoute] Guid id, [FromBody] SaveEmployeeCommand command)
        {
            command.Id = id;
            return Ok(await _command.Send(command));
        }

        /// <summary>Creates the records of the existing teachers (safe to repeat); the caller picks the position to assign.</summary>
        [HttpPost("import-teachers")]
        [HasPermission(OrganizationAuthorizationCatalog.EmployeeManage)]
        public async Task<ActionResult<ImportTeachersResult>> ImportTeachers([FromBody] ImportTeachersCommand command) =>
            Ok(await _command.Send(command));

        [HttpPost("{employeeId:guid}/Assignments")]
        [HasPermission(OrganizationAuthorizationCatalog.AssignmentManage)]
        public async Task<ActionResult<Guid>> CreateAssignment([FromRoute] Guid employeeId, [FromBody] SaveAssignmentCommand command)
        {
            command.Id = null;
            command.EmployeeId = employeeId;
            return Ok(await _command.Send(command));
        }

        [HttpPut("{employeeId:guid}/Assignments/{id:guid}")]
        [HasPermission(OrganizationAuthorizationCatalog.AssignmentManage)]
        public async Task<ActionResult<Guid>> UpdateAssignment([FromRoute] Guid employeeId, [FromRoute] Guid id, [FromBody] SaveAssignmentCommand command)
        {
            command.Id = id;
            command.EmployeeId = employeeId;
            return Ok(await _command.Send(command));
        }

        [HttpDelete("{employeeId:guid}/Assignments/{id:guid}")]
        [HasPermission(OrganizationAuthorizationCatalog.AssignmentManage)]
        public async Task<IActionResult> DeleteAssignment([FromRoute] Guid employeeId, [FromRoute] Guid id)
        {
            await _command.Send(new DeleteAssignmentCommand { Id = id });
            return NoContent();
        }
    }
}
