using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Modules.Organization.Contracts;
using Modules.Timesheet.Authorization;

namespace Modules.Timesheet.Application.Services
{
    /// <summary>Who may record and submit their own timesheets (the port is in Organization.Contracts): holders of SUBMIT.</summary>
    public sealed class TimesheetUserSource : ITimesheetUserSource
    {
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;

        public TimesheetUserSource(IUserDirectory directory, ITenantContext tenant)
        {
            _directory = directory;
            _tenant = tenant;
        }

        public async Task<IReadOnlySet<Guid>> GetUsersWhoRecordTimesheetsAsync(CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(_tenant.TenantId)) return new HashSet<Guid>();
            var holders = await _directory.GetByPermissionAsync(_tenant.TenantId, TimesheetAuthorizationCatalog.Submit,
                includeAdministrators: true, cancellationToken);
            return holders.Select(u => u.Id).ToHashSet();
        }
    }
}
