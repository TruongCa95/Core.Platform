using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modules.Timesheet.Application.Services;

namespace Modules.Timesheet.Api
{
    /// <summary>Month closing: the admin locks a month, teachers review and submit it, the admin finalizes or reopens it.</summary>
    [ApiController]
    [Authorize]
    [Route("api/TimesheetClosing")]
    public class TimesheetClosingController : ControllerBase
    {
        private readonly ITimesheetClosingService _service;

        public TimesheetClosingController(ITimesheetClosingService service) => _service = service;

        public sealed record SetLockRequest(int Year, int Month, DateTimeOffset? LockAt, bool Notify = true);

        public sealed record MonthRequest(int Year, int Month);

        public sealed record TeacherMonthRequest(Guid TeacherId, int Year, int Month);

        /// <summary>Whether the month is locked and what the caller may do with it.</summary>
        [HttpGet("status")]
        public async Task<ActionResult<MonthStatusDto>> GetStatus([FromQuery] int year, [FromQuery] int month, CancellationToken cancellationToken)
            => Ok(await _service.GetStatusAsync(year, month, cancellationToken));

        /// <summary>Admin: every teacher with their submission state for the month.</summary>
        [HttpGet("submissions")]
        public async Task<ActionResult<IReadOnlyList<SubmissionRowDto>>> GetSubmissions([FromQuery] int year, [FromQuery] int month, CancellationToken cancellationToken)
            => Ok(await _service.GetSubmissionsAsync(year, month, cancellationToken));

        /// <summary>Admin: set (or clear, with a null lockAt) the moment the month locks for teachers.</summary>
        [HttpPut("period")]
        public async Task<ActionResult<MonthStatusDto>> SetLock([FromBody] SetLockRequest request, CancellationToken cancellationToken)
            => Ok(await _service.SetLockAsync(request.Year, request.Month, request.LockAt?.UtcDateTime, request.Notify, cancellationToken));

        /// <summary>Teacher: hand the reviewed month to the admin.</summary>
        [HttpPost("submit")]
        public async Task<IActionResult> Submit([FromBody] MonthRequest request, CancellationToken cancellationToken)
        {
            await _service.SubmitAsync(request.Year, request.Month, cancellationToken);
            return Ok(true);
        }

        /// <summary>Admin: close the month for a teacher ("chốt công").</summary>
        [HttpPost("finalize")]
        public async Task<IActionResult> Finalize([FromBody] TeacherMonthRequest request, CancellationToken cancellationToken)
        {
            await _service.FinalizeAsync(request.TeacherId, request.Year, request.Month, cancellationToken);
            return Ok(true);
        }

        /// <summary>Admin: let a teacher edit a locked month again.</summary>
        [HttpPost("reopen")]
        public async Task<IActionResult> Reopen([FromBody] TeacherMonthRequest request, CancellationToken cancellationToken)
        {
            await _service.ReopenAsync(request.TeacherId, request.Year, request.Month, cancellationToken);
            return Ok(true);
        }
    }
}
