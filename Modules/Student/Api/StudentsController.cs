using Modules.Student.Authorization;
using BuildingBlocks.Security;
using BuildingBlocks.Models;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Student.Application.Commands.CreateStudents;
using Modules.Student.Application.Commands.DeleteStudent;
using Modules.Student.Application.Commands.UpdateStudents;
using Modules.Student.Application.Queries.GetListStudent;

namespace Modules.Student.Api
{
    // The route prefix is kept as "api/TimeSheets/Students" so existing clients keep working.
    [ApiController]
    [Route("api/TimeSheets/Students")]
    public class StudentsController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;

        public StudentsController(ICommandRunner command, IQueryRunner query)
        {
            _command = command;
            _query = query;
        }

        [HttpPost]
        [HasPermission(StudentAuthorizationCatalog.Create)]
        public async Task<IActionResult> CreateStudent([FromBody] CreateStudentCommand command)
        {
            var id = await _command.Send(command);
            return Ok(id);
        }

        [HttpGet]
        [HasPermission(StudentAuthorizationCatalog.View)]
        public async Task<ActionResult<PagedResult<GetListStudentQueryResult>>> GetStudents(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? search = null,
            [FromQuery] bool? isActive = null,
            [FromQuery] Guid? classroomId = null,
            [FromQuery] Guid? orgUnitId = null)
        {
            var result = await _query.Send(new GetListStudentQuery
            {
                Page = page,
                PageSize = pageSize,
                Search = search,
                IsActive = isActive,
                ClassroomId = classroomId,
                OrgUnitId = orgUnitId
            });
            if (result == null || !result.Items.Any())
            {
                return NotFound();
            }
            return Ok(result);
        }

        [HttpPut("{id}")]
        [HasPermission(StudentAuthorizationCatalog.Update)]
        public async Task<IActionResult> UpdateStudent([FromRoute] Guid id, [FromBody] UpdateStudentCommand command)
        {
            if (command.Id == Guid.Empty)
            {
                command.Id = id;
            }

            var result = await _command.Send(command);
            return result ? Ok(true) : NotFound();
        }

        [HttpDelete("{id}")]
        [HasPermission(StudentAuthorizationCatalog.Delete)]
        public async Task<IActionResult> DeleteStudent([FromRoute] Guid id)
        {
            var result = await _command.Send(new DeleteStudentByIdCommand { Id = id });
            return result ? Ok(true) : NotFound();
        }
    }
}
