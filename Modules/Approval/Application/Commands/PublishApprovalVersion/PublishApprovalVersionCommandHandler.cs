using System.Data;
using BuildingBlocks.Identity;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Application.Messages;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Commands.PublishApprovalVersion
{
    public sealed class PublishApprovalVersionCommandHandler : IRequestHandler<PublishApprovalVersionCommand, ApprovalDraftResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ApprovalProcessRegistry _registry;
        private readonly IApprovalPublishValidator _validator;
        private readonly ICurrentUserService _currentUser;
        private readonly IApprovalAuditLog _audit;

        public PublishApprovalVersionCommandHandler(IUnitOfWork unitOfWork, ApprovalProcessRegistry registry, IApprovalPublishValidator validator,
            ICurrentUserService currentUser, IApprovalAuditLog audit)
        {
            _unitOfWork = unitOfWork;
            _registry = registry;
            _validator = validator;
            _currentUser = currentUser;
            _audit = audit;
        }

        public async Task<ApprovalDraftResult> Handle(PublishApprovalVersionCommand request, CancellationToken cancellationToken)
        {
            var definition = await _unitOfWork.ApprovalDefinitions.GetListByCondition(d => d.Id == request.DefinitionId).FirstOrDefaultAsync(cancellationToken)
                             ?? throw new KeyNotFoundException(ApprovalMessages.DefinitionNotFound);
            var version = await _unitOfWork.ApprovalDefinitionVersions.GetListByCondition(v => v.Id == request.VersionId && v.DefinitionId == definition.Id).FirstOrDefaultAsync(cancellationToken)
                          ?? throw new KeyNotFoundException(ApprovalMessages.VersionNotFound);
            if (version.Status != ApprovalVersionStatus.Draft) throw new DuplicateNameException(ApprovalMessages.VersionNotDraft);
            if (version.Version != request.ExpectedVersion) throw new DuplicateNameException(ApprovalMessages.StaleDefinition);

            var process = _registry.Find(definition.ProcessType) ?? throw new ArgumentException(ApprovalMessages.ProcessNotRegistered);
            var levels = await _unitOfWork.ApprovalLevels.GetAll().Where(l => l.DefinitionVersionId == version.Id).OrderBy(l => l.Order).ToListAsync(cancellationToken);
            var report = await _validator.ValidateAsync(process, definition.OrgUnitId, version, levels, request.Samples, cancellationToken);
            if (report.Errors.Count > 0) throw new ArgumentException(string.Format(ApprovalMessages.PublishErrors, string.Join(" ", report.Errors)));
            if (report.Warnings.Count > 0 && !request.AcknowledgeWarnings)
                throw new DuplicateNameException(string.Format(ApprovalMessages.PublishWarningsNeedAck, string.Join(" ", report.Warnings)));

            var now = DateTime.UtcNow;
            if (definition.PublishedVersionId is { } previousId)
            {
                var previous = await _unitOfWork.ApprovalDefinitionVersions.GetListByCondition(v => v.Id == previousId).FirstOrDefaultAsync(cancellationToken);
                if (previous != null)
                {
                    previous.Status = ApprovalVersionStatus.Retired;
                    previous.RetiredAt = now;
                    previous.Version++;
                    previous.UpdatedDate = now;
                }
            }

            version.Status = ApprovalVersionStatus.Published;
            version.PublishedAt = now;
            version.PublishedById = (await _currentUser.GetAsync(cancellationToken)).UserId;
            version.Version++;
            version.UpdatedDate = now;
            definition.PublishedVersionId = version.Id;
            definition.Version++;
            definition.UpdatedDate = now;

            await _audit.RecordConfigurationAsync(ApprovalAuditActions.EntityDefinition, definition.Id.ToString(), ApprovalAuditActions.VersionPublished,
                string.Format(ApprovalMessages.AuditVersionPublished, version.VersionNo, definition.Name), null, null, null, cancellationToken);
            await _unitOfWork.CompleteAsync();
            return new ApprovalDraftResult { DefinitionId = definition.Id, VersionId = version.Id, VersionNo = version.VersionNo, VersionToken = version.Version };
        }
    }
}
