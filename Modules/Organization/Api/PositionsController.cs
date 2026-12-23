using BuildingBlocks.Security;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Organization.Application.Commands.SavePosition;
using Modules.Organization.Application.Queries.GetListPosition;
using Modules.Organization.Authorization;

namespace Modules.Organization.Api
{
    /// <summary>The tenant's job positions (HR data; a position grants no permission).</summary>
    [ApiController]
    [Route("api/Organization/Positions")]
    public sealed class PositionsController : ControllerBase
    {
        private readonly ICommandRunner _command;
        private readonly IQueryRunner _query;

        public PositionsController(ICommandRunner command, IQueryRunner query)
        {
            _command = command;
            _query = query;
        }

        [HttpGet]
        [HasPermission(OrganizationAuthorizationCatalog.EmployeeView)]
        public async Task<ActionResult<IReadOnlyList<PositionResult>>> GetPositions([FromQuery] bool includeInactive = false) =>
            Ok(await _query.Send(new GetListPositionQuery { IncludeInactive = includeInactive }));

        [HttpPost]
        [HasPermission(OrganizationAuthorizationCatalog.PositionManage)]
        public async Task<ActionResult<Guid>> CreatePosition([FromBody] SavePositionCommand command)
        {
            command.Id = null;
            return Ok(await _command.Send(command));
        }

        [HttpPut("{id:guid}")]
        [HasPermission(OrganizationAuthorizationCatalog.PositionManage)]
        public async Task<ActionResult<Guid>> UpdatePosition([FromRoute] Guid id, [FromBody] SavePositionCommand command)
        {
            command.Id = id;
            return Ok(await _command.Send(command));
        }
    }
}
