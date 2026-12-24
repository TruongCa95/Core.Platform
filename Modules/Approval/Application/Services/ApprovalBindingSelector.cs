using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Modules.Approval.Application.Services
{
    /// <inheritdoc />
    public sealed class ApprovalBindingSelector : IApprovalBindingSelector
    {
        private readonly IUnitOfWork _unitOfWork;

        public ApprovalBindingSelector(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<ApprovalBinding?> SelectAsync(string processType, IReadOnlyCollection<Guid> orgUnitIds, CancellationToken cancellationToken = default)
        {
            var units = orgUnitIds.Distinct().ToList();
            if (units.Count == 1)
            {
                var own = await FindPublishedAsync(processType, units[0], cancellationToken);
                if (own != null) return own;
            }
            return await FindPublishedAsync(processType, null, cancellationToken);
        }

        public async Task<ApprovalBinding?> FindPublishedAsync(string processType, Guid? orgUnitId, CancellationToken cancellationToken = default)
        {
            var key = ApprovalScopeKeys.For(orgUnitId);
            var definition = await _unitOfWork.ApprovalDefinitions.GetAll()
                .FirstOrDefaultAsync(d => d.ProcessType == processType && d.ScopeKey == key && d.IsActive, cancellationToken);
            if (definition?.PublishedVersionId is not { } versionId) return null;

            var version = await _unitOfWork.ApprovalDefinitionVersions.GetAll()
                .FirstOrDefaultAsync(v => v.Id == versionId && v.Status == ApprovalVersionStatus.Published, cancellationToken);
            if (version == null) return null;

            var levels = await _unitOfWork.ApprovalLevels.GetAll().Where(l => l.DefinitionVersionId == versionId).OrderBy(l => l.Order).ToListAsync(cancellationToken);
            return levels.Count == 0 ? null : new ApprovalBinding(definition, version, levels);
        }
    }
}
