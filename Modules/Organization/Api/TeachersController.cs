using BuildingBlocks.Security;
using Infrastructure.Query;
using Microsoft.AspNetCore.Mvc;
using Modules.Organization.Application.Queries.GetTeachers;
using Modules.Organization.Authorization;

namespace Modules.Organization.Api
{
    /// <summary>Teachers to choose from when giving a class or scheduling a session (names only).</summary>
    [ApiController]
    [Route("api/Organization/Teachers")]
    public sealed class TeachersController : ControllerBase
    {
        private readonly IQueryRunner _query;

        public TeachersController(IQueryRunner query) => _query = query;

        [HttpGet]
        [HasPermission(OrganizationAuthorizationCatalog.TeacherView)]
        public async Task<ActionResult<IReadOnlyList<TeacherResult>>> GetTeachers([FromQuery] Guid? orgUnitId = null, [FromQuery] DateTime? onDate = null) =>
            Ok(await _query.Send(new GetTeachersQuery { OrgUnitId = orgUnitId, OnDate = onDate }));
    }
}
