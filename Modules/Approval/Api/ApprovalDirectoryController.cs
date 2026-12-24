using BuildingBlocks.Security;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Approval.Application.Queries.GetListApprovalEligibleUser;
using Modules.Approval.Application.Queries.GetListApprovalRole;
using Modules.Approval.Application.Services;
using Modules.Approval.Authorization;

namespace Modules.Approval.Api
{
    /// <summary>Pickers for the level editor: roles and users who may approve.</summary>
    [ApiController]
    [Route("api/Approval")]
    public sealed class ApprovalDirectoryController : ControllerBase
    {
        private readonly IQueryRunner _query;

        public ApprovalDirectoryController(IQueryRunner query) => _query = query;

        [HttpGet("Roles")]
        [HasPermission(ApprovalAuthorizationCatalog.DefinitionManage)]
        public async Task<ActionResult<IReadOnlyList<ApprovalRoleResult>>> GetRoles() => Ok(await _query.Send(new GetListApprovalRoleQuery()));

        [HttpGet("EligibleUsers")]
        [HasPermission(ApprovalAuthorizationCatalog.DefinitionManage)]
        public async Task<ActionResult<IReadOnlyList<ApprovalUserResult>>> GetEligibleUsers([FromQuery] Guid? orgUnitId = null) =>
            Ok(await _query.Send(new GetListApprovalEligibleUserQuery { OrgUnitId = orgUnitId }));
    }
}
