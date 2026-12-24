using BuildingBlocks.Security;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Approval.Application.Commands.CopyApprovalVersion;
using Modules.Approval.Application.Commands.CreateApprovalDefinition;
using Modules.Approval.Application.Commands.PublishApprovalVersion;
using Modules.Approval.Application.Commands.RetireApprovalVersion;
using Modules.Approval.Application.Commands.SaveApprovalDraft;
using Modules.Approval.Application.Queries.GetApprovalVersion;
using Modules.Approval.Application.Queries.GetListApprovalDefinition;
using Modules.Approval.Application.Queries.SimulateApprovalVersion;
using Modules.Approval.Application.Services;
using Modules.Approval.Authorization;

namespace Modules.Approval.Api
{
    /// <summary>Approval flow definitions: drafts, publishing, simulation. A published version is never edited.</summary>
    [ApiController]
    [Route("api/Approval")]
    public sealed class ApprovalDefinitionsController : ControllerBase
    {
        private readonly IQueryRunner _query;
        private readonly ICommandRunner _command;

        public ApprovalDefinitionsController(IQueryRunner query, ICommandRunner command)
        {
            _query = query;
            _command = command;
        }

        [HttpGet("Definitions")]
        [HasPermission(ApprovalAuthorizationCatalog.DefinitionView)]
        public async Task<ActionResult<GetListApprovalDefinitionQueryResult>> GetDefinitions([FromQuery] string? processType = null) =>
            Ok(await _query.Send(new GetListApprovalDefinitionQuery { ProcessType = processType }));

        [HttpGet("Definitions/{definitionId:guid}/Versions/{versionId:guid}")]
        [HasPermission(ApprovalAuthorizationCatalog.DefinitionView)]
        public async Task<ActionResult<GetApprovalVersionQueryResult>> GetVersion(Guid definitionId, Guid versionId) =>
            Ok(await _query.Send(new GetApprovalVersionQuery { DefinitionId = definitionId, VersionId = versionId }));

        [HttpPost("Definitions")]
        [HasPermission(ApprovalAuthorizationCatalog.DefinitionManage)]
        public async Task<ActionResult<ApprovalDraftResult>> Create([FromBody] CreateApprovalDefinitionCommand command) => Ok(await _command.Send(command));

        [HttpPut("Definitions/{definitionId:guid}/Versions/{versionId:guid}")]
        [HasPermission(ApprovalAuthorizationCatalog.DefinitionManage)]
        public async Task<ActionResult<ApprovalDraftResult>> SaveDraft(Guid definitionId, Guid versionId, [FromBody] SaveApprovalDraftCommand command)
        {
            command.DefinitionId = definitionId;
            command.VersionId = versionId;
            return Ok(await _command.Send(command));
        }

        [HttpPost("Definitions/{definitionId:guid}/Versions/{versionId:guid}/Copy")]
        [HasPermission(ApprovalAuthorizationCatalog.DefinitionManage)]
        public async Task<ActionResult<ApprovalDraftResult>> Copy(Guid definitionId, Guid versionId) =>
            Ok(await _command.Send(new CopyApprovalVersionCommand { DefinitionId = definitionId, FromVersionId = versionId }));

        [HttpPost("Definitions/{definitionId:guid}/Versions/{versionId:guid}/Publish")]
        [HasPermission(ApprovalAuthorizationCatalog.DefinitionPublish)]
        public async Task<ActionResult<ApprovalDraftResult>> Publish(Guid definitionId, Guid versionId, [FromBody] PublishApprovalVersionCommand command)
        {
            command.DefinitionId = definitionId;
            command.VersionId = versionId;
            return Ok(await _command.Send(command));
        }

        [HttpPost("Definitions/{definitionId:guid}/Versions/{versionId:guid}/Retire")]
        [HasPermission(ApprovalAuthorizationCatalog.DefinitionPublish)]
        public async Task<ActionResult<ApprovalDraftResult>> Retire(Guid definitionId, Guid versionId, [FromBody] RetireApprovalVersionCommand command)
        {
            command.DefinitionId = definitionId;
            command.VersionId = versionId;
            return Ok(await _command.Send(command));
        }

        [HttpPost("Definitions/{definitionId:guid}/Versions/{versionId:guid}/Simulate")]
        [HasPermission(ApprovalAuthorizationCatalog.DefinitionView)]
        public async Task<ActionResult<SimulateApprovalVersionQueryResult>> Simulate(Guid definitionId, Guid versionId, [FromBody] SimulateApprovalVersionQuery query)
        {
            query.DefinitionId = definitionId;
            query.VersionId = versionId;
            return Ok(await _query.Send(query));
        }
    }
}
