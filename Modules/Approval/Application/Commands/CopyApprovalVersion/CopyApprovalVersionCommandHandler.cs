using System.Data;
using Domain.Entities.Approval;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Application.Messages;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Commands.CopyApprovalVersion
{
    public sealed class CopyApprovalVersionCommandHandler : IRequestHandler<CopyApprovalVersionCommand, ApprovalDraftResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IApprovalAuditLog _audit;

        public CopyApprovalVersionCommandHandler(IUnitOfWork unitOfWork, IApprovalAuditLog audit)
        {
            _unitOfWork = unitOfWork;
            _audit = audit;
        }

        public async Task<ApprovalDraftResult> Handle(CopyApprovalVersionCommand request, CancellationToken cancellationToken)
        {
            var definition = await _unitOfWork.ApprovalDefinitions.GetAll().FirstOrDefaultAsync(d => d.Id == request.DefinitionId, cancellationToken)
                             ?? throw new KeyNotFoundException(ApprovalMessages.DefinitionNotFound);
            var source = await _unitOfWork.ApprovalDefinitionVersions.GetAll().FirstOrDefaultAsync(v => v.Id == request.FromVersionId && v.DefinitionId == definition.Id, cancellationToken)
                         ?? throw new KeyNotFoundException(ApprovalMessages.VersionNotFound);
            if (source.Status == ApprovalVersionStatus.Draft) throw new ArgumentException(ApprovalMessages.CopyNeedsPublished);

            var versions = await _unitOfWork.ApprovalDefinitionVersions.GetAll().Where(v => v.DefinitionId == definition.Id).Select(v => new { v.VersionNo, v.Status }).ToListAsync(cancellationToken);
            if (versions.Any(v => v.Status == ApprovalVersionStatus.Draft)) throw new DuplicateNameException(ApprovalMessages.DraftExists);

            var copy = new ApprovalDefinitionVersion
            {
                DefinitionId = definition.Id, VersionNo = versions.Max(v => v.VersionNo) + 1, Status = ApprovalVersionStatus.Draft, AllowSelfSubmit = source.AllowSelfSubmit,
                AllowOnBehalf = source.AllowOnBehalf, OnBehalfReasonCodes = source.OnBehalfReasonCodes, OnBehalfRequiresNote = source.OnBehalfRequiresNote
            };
            await _unitOfWork.ApprovalDefinitionVersions.AddAsync(copy);
            var levels = await _unitOfWork.ApprovalLevels.GetAll().Where(l => l.DefinitionVersionId == source.Id).OrderBy(l => l.Order).ToListAsync(cancellationToken);
            if (levels.Count > 0) await _unitOfWork.ApprovalLevels.AddRangeAsync(levels.Select(l => ApprovalLevelMapper.Copy(l, copy.Id)));

            await _audit.RecordConfigurationAsync(ApprovalAuditActions.EntityDefinition, definition.Id.ToString(), ApprovalAuditActions.VersionCopied,
                string.Format(ApprovalMessages.AuditVersionCopied, source.VersionNo, definition.Name), null, null, null, cancellationToken);
            await _unitOfWork.CompleteAsync();
            return new ApprovalDraftResult { DefinitionId = definition.Id, VersionId = copy.Id, VersionNo = copy.VersionNo, VersionToken = copy.Version };
        }
    }
}
