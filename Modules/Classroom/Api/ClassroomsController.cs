using Modules.Classroom.Authorization;
using BuildingBlocks.Security;
using BuildingBlocks.Models;
using Domain.Enums;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Classroom.Application.Commands.CreateClassroom;
using Modules.Classroom.Application.Commands.DeleteClassroom;
using Modules.Classroom.Application.Commands.UpdateClassrooms;
using Modules.Classroom.Application.Queries.GetListClassroom;

namespace Modules.Classroom.Api
{
    // The route prefix is kept as "api/TimeSheets/Classrooms" so existing clients keep working.
    [ApiController]
    [Route("api/TimeSheets/Classrooms")]
    public class ClassroomsController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;

        public ClassroomsController(ICommandRunner command, IQueryRunner query)
        {
            _command = command;
            _query = query;
        }

        [HttpPost]
        [HasPermission(ClassroomAuthorizationCatalog.Create)]
        public async Task<IActionResult> CreateClassroom([FromBody] CreateClassroomCommand command)
        {
            var id = await _command.Send(command);
            return Ok(id);
        }

        [HttpGet]
        [HasPermission(ClassroomAuthorizationCatalog.View)]
        public async Task<ActionResult<PagedResult<GetListClassroomQueryResult>>> GetClassrooms(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? search = null,
            [FromQuery] Guid? orgUnitId = null,
            [FromQuery] DeliveryModeEnums? deliveryMode = null)
        {
            var result = await _query.Send(new GetListClassroomQuery
            {
                Page = page,
                PageSize = pageSize,
                Search = search,
                OrgUnitId = orgUnitId,
                DeliveryMode = deliveryMode
            });
            if (result == null || !result.Items.Any())
            {
                return NotFound();
            }
            return Ok(result);
        }

        [HttpGet("{id}")]
        [HasPermission(ClassroomAuthorizationCatalog.View)]
        public async Task<ActionResult<GetClassroomQueryResult>> GetClassroomById([FromRoute] Guid id)
        {
            var result = await _query.Send(new GetClassroomQuery
            {
                ClassrooId = id,
            });
            if (result == null)
            {
                return NotFound();
            }
            return Ok(result);
        }

        [HttpPut("{id}")]
        [HasPermission(ClassroomAuthorizationCatalog.Update)]
        public async Task<IActionResult> UpdateClassroom([FromRoute] Guid id, [FromBody] UpdateClassroomCommand command)
        {
            if (command.Id == Guid.Empty)
            {
                command.Id = id;
            }

            var result = await _command.Send(command);
            return result ? Ok(true) : NotFound();
        }

        [HttpDelete("{id}")]
        [HasPermission(ClassroomAuthorizationCatalog.Delete)]
        public async Task<IActionResult> DeleteClassroom([FromRoute] Guid id)
        {
            var result = await _command.Send(new DeleteClassroomByIdCommand { Id = id });
            return result ? Ok(true) : NotFound();
        }
    }
}
