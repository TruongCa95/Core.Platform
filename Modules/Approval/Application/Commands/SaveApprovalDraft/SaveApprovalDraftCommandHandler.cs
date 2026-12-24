using System.Data;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Application.Messages;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Commands.SaveApprovalDraft
{
    public sealed class SaveApprovalDraftCommandHandler : IRequestHandler<SaveApprovalDraftCommand, ApprovalDraftResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IApprovalAuditLog _audit;

        public SaveApprovalDraftCommandHandler(IUnitOfWork unitOfWork, IApprovalAuditLog audit)
        {
            _unitOfWork = unitOfWork;
            _audit = audit;
        }

        public async Task<ApprovalDraftResult> Handle(SaveApprovalDraftCommand request, CancellationToken cancellationToken)
        {
            var definition = await _unitOfWork.ApprovalDefinitions.GetListByCondition(d => d.Id == request.DefinitionId).FirstOrDefaultAsync(cancellationToken)
                             ?? throw new KeyNotFoundException(ApprovalMessages.DefinitionNotFound);
            var version = await _unitOfWork.ApprovalDefinitionVersions.GetListByCondition(v => v.Id == request.VersionId && v.DefinitionId == definition.Id).FirstOrDefaultAsync(cancellationToken)
                          ?? throw new KeyNotFoundException(ApprovalMessages.VersionNotFound);
            // A published or retired version is immutable: edit means copy to a draft.
            if (version.Status != ApprovalVersionStatus.Draft) throw new DuplicateNameException(ApprovalMessages.VersionImmutable);
            if (version.Version != request.ExpectedVersion) throw new DuplicateNameException(ApprovalMessages.StaleDefinition);

            var old = await _unitOfWork.ApprovalLevels.GetListByCondition(l => l.DefinitionVersionId == version.Id).Select(l => l.Id).ToListAsync(cancellationToken);
            if (old.Count > 0) await _unitOfWork.ApprovalLevels.DeleteByIdsAsync(old);
            var levels = request.Levels.Select((dto, index) => ApprovalLevelMapper.ToEntity(dto, version.Id, index + 1)).ToList();
            if (levels.Select(l => l.StepKey).Distinct().Count() != levels.Count) throw new ArgumentException(ApprovalMessages.StepKeyDuplicate);
            if (levels.Count > 0) await _unitOfWork.ApprovalLevels.AddRangeAsync(levels);

            version.AllowSelfSubmit = request.AllowSelfSubmit;
            version.AllowOnBehalf = request.AllowOnBehalf;
            version.OnBehalfReasonCodes = ApprovalLists.Join(request.OnBehalfReasonCodes.Select(c => c.Trim()).Where(c => c.Length > 0).Distinct());
            version.OnBehalfRequiresNote = request.OnBehalfRequiresNote;
            version.Version++;
            version.UpdatedDate = DateTime.UtcNow;

            await _audit.RecordConfigurationAsync(ApprovalAuditActions.EntityDefinition, definition.Id.ToString(), ApprovalAuditActions.DraftSaved,
                string.Format(ApprovalMessages.AuditDraftSaved, version.VersionNo, definition.Name), null, null, null, cancellationToken);
            await _unitOfWork.CompleteAsync();
            return new ApprovalDraftResult { DefinitionId = definition.Id, VersionId = version.Id, VersionNo = version.VersionNo, VersionToken = version.Version };
        }
    }
}
