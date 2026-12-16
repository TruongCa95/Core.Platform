using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Timesheet.Authorization;

namespace Modules.Timesheet.Application.Services
{
    public interface ITimesheetLockGuard
    {
        /// <summary>Throws <see cref="TimesheetLockedException"/> when the caller may not change timesheets dated in any of these months.</summary>
        Task EnsureCanEditAsync(IEnumerable<DateTime> dates, CancellationToken cancellationToken = default);
    }
}
