using System.Data;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Application.Messages;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Commands.RetireApprovalVersion
{
    public sealed class RetireApprovalVersionCommandHandler : IRequestHandler<RetireApprovalVersionCommand, ApprovalDraftResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IApprovalAuditLog _audit;

        public RetireApprovalVersionCommandHandler(IUnitOfWork unitOfWork, IApprovalAuditLog audit)
        {
            _unitOfWork = unitOfWork;
            _audit = audit;
        }

        public async Task<ApprovalDraftResult> Handle(RetireApprovalVersionCommand request, CancellationToken cancellationToken)
        {
            var definition = await _unitOfWork.ApprovalDefinitions.GetListByCondition(d => d.Id == request.DefinitionId).FirstOrDefaultAsync(cancellationToken)
                             ?? throw new KeyNotFoundException(ApprovalMessages.DefinitionNotFound);
            var version = await _unitOfWork.ApprovalDefinitionVersions.GetListByCondition(v => v.Id == request.VersionId && v.DefinitionId == definition.Id).FirstOrDefaultAsync(cancellationToken)
                          ?? throw new KeyNotFoundException(ApprovalMessages.VersionNotFound);
            if (version.Status != ApprovalVersionStatus.Published) throw new DuplicateNameException(ApprovalMessages.VersionNotPublished);
            if (version.Version != request.ExpectedVersion) throw new DuplicateNameException(ApprovalMessages.StaleDefinition);

            // The tenant default is the fallback of every unit: it cannot disappear while the process is switched on.
            if (definition.OrgUnitId == null
                && await _unitOfWork.ApprovalProcessSettings.GetAll().AnyAsync(s => s.ProcessType == definition.ProcessType && s.Mode != ApprovalMode.Off, cancellationToken))
                throw new DuplicateNameException(ApprovalMessages.RetireWhileEnabled);

            var now = DateTime.UtcNow;
            version.Status = ApprovalVersionStatus.Retired;
            version.RetiredAt = now;
            version.Version++;
            version.UpdatedDate = now;
            if (definition.PublishedVersionId == version.Id)
            {
                definition.PublishedVersionId = null;
                definition.Version++;
                definition.UpdatedDate = now;
            }

            await _audit.RecordConfigurationAsync(ApprovalAuditActions.EntityDefinition, definition.Id.ToString(), ApprovalAuditActions.VersionRetired,
                string.Format(ApprovalMessages.AuditVersionRetired, version.VersionNo, definition.Name), null, null, null, cancellationToken);
            await _unitOfWork.CompleteAsync();
            return new ApprovalDraftResult { DefinitionId = definition.Id, VersionId = version.Id, VersionNo = version.VersionNo, VersionToken = version.Version };
        }
    }
}
