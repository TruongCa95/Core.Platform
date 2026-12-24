using System.Data;
using BuildingBlocks.Identity;
using BuildingBlocks.Messages;
using BuildingBlocks.Models;
using Domain.Entities.Approval;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Application.Messages;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Commands.CreateApprovalDefinition
{
    public sealed class CreateApprovalDefinitionCommandHandler : IRequestHandler<CreateApprovalDefinitionCommand, ApprovalDraftResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ApprovalProcessRegistry _registry;
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;
        private readonly IApprovalAuditLog _audit;

        public CreateApprovalDefinitionCommandHandler(IUnitOfWork unitOfWork, ApprovalProcessRegistry registry, IUserDirectory directory, ITenantContext tenant, IApprovalAuditLog audit)
        {
            _unitOfWork = unitOfWork;
            _registry = registry;
            _directory = directory;
            _tenant = tenant;
            _audit = audit;
        }

        public async Task<ApprovalDraftResult> Handle(CreateApprovalDefinitionCommand request, CancellationToken cancellationToken)
        {
            var process = _registry.Find(request.ProcessType) ?? throw new ArgumentException(ApprovalMessages.ProcessNotRegistered);
            if (request.OrgUnitId is { } unitId)
            {
                if (!process.AllowUnitOverride) throw new ArgumentException(ApprovalMessages.UnitOverrideNotAllowed);
                var units = await _directory.GetOrgUnitsAsync(_tenant.TenantId ?? throw new ArgumentException(SharedMessages.TenantUnknown), cancellationToken);
                if (!units.Any(u => u.Id == unitId && u.IsActive)) throw new ArgumentException(SharedMessages.OrgUnitUnusable);
            }

            var scopeKey = ApprovalScopeKeys.For(request.OrgUnitId);
            if (await _unitOfWork.ApprovalDefinitions.GetAll().AnyAsync(d => d.ProcessType == request.ProcessType && d.ScopeKey == scopeKey, cancellationToken))
                throw new DuplicateNameException(ApprovalMessages.DefinitionExists);

            var definition = new ApprovalDefinition { ProcessType = request.ProcessType, ScopeKey = scopeKey, OrgUnitId = request.OrgUnitId, Name = request.Name.Trim() };
            var version = new ApprovalDefinitionVersion { DefinitionId = definition.Id, VersionNo = 1, Status = ApprovalVersionStatus.Draft };
            await _unitOfWork.ApprovalDefinitions.AddAsync(definition);
            await _unitOfWork.ApprovalDefinitionVersions.AddAsync(version);
            await _audit.RecordConfigurationAsync(ApprovalAuditActions.EntityDefinition, definition.Id.ToString(), ApprovalAuditActions.DefinitionCreated,
                string.Format(ApprovalMessages.AuditDefinitionCreated, definition.Name), null, null, null, cancellationToken);
            await _unitOfWork.CompleteAsync();
            return new ApprovalDraftResult { DefinitionId = definition.Id, VersionId = version.Id, VersionNo = 1, VersionToken = version.Version };
        }
    }
}
