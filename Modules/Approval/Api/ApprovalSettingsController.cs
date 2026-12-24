using BuildingBlocks.Security;
using Infrastructure.Command;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Approval.Application.Commands.SetApprovalProcessMode;
using Modules.Approval.Application.Queries.GetListApprovalProcessSetting;
using Modules.Approval.Authorization;

namespace Modules.Approval.Api
{
    /// <summary>Per process (and optionally per unit) mode Off / Shadow / Enforce. Nothing is enabled by default.</summary>
    [ApiController]
    [Route("api/Approval/Settings")]
    public sealed class ApprovalSettingsController : ControllerBase
    {
        private readonly IQueryRunner _query;
        private readonly ICommandRunner _command;

        public ApprovalSettingsController(IQueryRunner query, ICommandRunner command)
        {
            _query = query;
            _command = command;
        }

        [HttpGet]
        [HasPermission(ApprovalAuthorizationCatalog.ProcessEnable)]
        public async Task<ActionResult<GetListApprovalProcessSettingQueryResult>> Get() => Ok(await _query.Send(new GetListApprovalProcessSettingQuery()));

        [HttpPut]
        [HasPermission(ApprovalAuthorizationCatalog.ProcessEnable)]
        public async Task<ActionResult<SetApprovalProcessModeResult>> Set([FromBody] SetApprovalProcessModeCommand command) => Ok(await _command.Send(command));
    }
}
