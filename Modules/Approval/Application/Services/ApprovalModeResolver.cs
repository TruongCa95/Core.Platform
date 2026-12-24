using Domain.Entities.Approval;
using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Modules.Approval.Application.Services
{
    /// <inheritdoc />
    public sealed class ApprovalModeResolver : IApprovalModeResolver
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ApprovalProcessRegistry _registry;

        public ApprovalModeResolver(IUnitOfWork unitOfWork, ApprovalProcessRegistry registry)
        {
            _unitOfWork = unitOfWork;
            _registry = registry;
        }

        public async Task<ApprovalMode> GetModeAsync(string processType, IReadOnlyCollection<Guid> orgUnitIds, int year, int month, CancellationToken cancellationToken = default)
        {
            // No registered process: nothing can run, whatever a stored setting says.
            if (!_registry.IsRunnable(processType)) return ApprovalMode.Off;

            var rows = await _unitOfWork.ApprovalProcessSettings.GetAll()
                .Where(s => s.ProcessType == processType && s.IsActive).ToListAsync(cancellationToken);
            var tenantRow = rows.FirstOrDefault(r => r.ScopeKey == ApprovalScopeKeys.Tenant);

            ApprovalMode For(Guid? unit)
            {
                var row = unit is { } id ? rows.FirstOrDefault(r => r.ScopeKey == ApprovalScopeKeys.For(id)) ?? tenantRow : tenantRow;
                return Effective(row, year, month);
            }

            if (orgUnitIds.Count == 0) return For(null);
            // A month touching several units is only as enabled as its least enabled unit.
            return orgUnitIds.Distinct().Select(u => For(u)).Min();
        }

        /// <summary>The setting's mode inside its months; outside them (or without a setting) Off.</summary>
        public static ApprovalMode Effective(ApprovalProcessSetting? row, int year, int month)
        {
            if (row == null || row.Mode == ApprovalMode.Off) return ApprovalMode.Off;
            var current = year * 12 + month;
            if (row.EnabledFromYear is { } fy && row.EnabledFromMonth is { } fm && current < fy * 12 + fm) return ApprovalMode.Off;
            if (row.EnabledToYear is { } ty && row.EnabledToMonth is { } tm && current > ty * 12 + tm) return ApprovalMode.Off;
            return row.Mode;
        }
    }
}
