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

namespace Modules.Approval.Application.Commands.SetApprovalProcessMode
{
    public sealed class SetApprovalProcessModeCommandHandler : IRequestHandler<SetApprovalProcessModeCommand, SetApprovalProcessModeResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ApprovalProcessRegistry _registry;
        private readonly IApprovalBindingSelector _bindings;
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;
        private readonly IApprovalAuditLog _audit;

        public SetApprovalProcessModeCommandHandler(IUnitOfWork unitOfWork, ApprovalProcessRegistry registry, IApprovalBindingSelector bindings, IUserDirectory directory,
            ITenantContext tenant, IApprovalAuditLog audit)
        {
            _unitOfWork = unitOfWork;
            _registry = registry;
            _bindings = bindings;
            _directory = directory;
            _tenant = tenant;
            _audit = audit;
        }

        public async Task<SetApprovalProcessModeResult> Handle(SetApprovalProcessModeCommand request, CancellationToken cancellationToken)
        {
            // Without a registered process (and its adapter) nothing can be switched on, whatever the data says.
            if (!_registry.IsRunnable(request.ProcessType)) throw new ArgumentException(ApprovalMessages.ProcessNotRegistered);
            var process = _registry.Find(request.ProcessType)!;

            if (request.OrgUnitId is { } unitId)
            {
                if (!process.AllowUnitOverride) throw new ArgumentException(ApprovalMessages.UnitOverrideNotAllowed);
                var units = await _directory.GetOrgUnitsAsync(_tenant.TenantId ?? throw new ArgumentException(SharedMessages.TenantUnknown), cancellationToken);
                if (!units.Any(u => u.Id == unitId && u.IsActive)) throw new ArgumentException(SharedMessages.OrgUnitUnusable);
            }

            var from = request.EnabledFromYear * 12 + request.EnabledFromMonth;
            var to = request.EnabledToYear * 12 + request.EnabledToMonth;
            if (request.Mode == ApprovalMode.Enforce && from == null) throw new ArgumentException(ApprovalMessages.ModeNeedsPeriod);
            if ((request.EnabledFromYear == null) != (request.EnabledFromMonth == null) || (request.EnabledToYear == null) != (request.EnabledToMonth == null)
                || (from != null && to != null && to < from)) throw new ArgumentException(ApprovalMessages.ModePeriodInvalid);

            if (request.Mode == ApprovalMode.Enforce)
            {
                var binding = await _bindings.FindPublishedAsync(request.ProcessType, request.OrgUnitId, cancellationToken)
                              ?? (request.OrgUnitId != null ? await _bindings.FindPublishedAsync(request.ProcessType, null, cancellationToken) : null);
                if (binding == null) throw new DuplicateNameException(ApprovalMessages.ModeNeedsBinding);
            }

            var scopeKey = ApprovalScopeKeys.For(request.OrgUnitId);
            var row = await _unitOfWork.ApprovalProcessSettings.GetListByCondition(s => s.ProcessType == request.ProcessType && s.ScopeKey == scopeKey).FirstOrDefaultAsync(cancellationToken);
            var before = row?.Mode.ToString() ?? ApprovalMode.Off.ToString();
            if (row == null)
            {
                row = new ApprovalProcessSetting { ProcessType = request.ProcessType, ScopeKey = scopeKey, OrgUnitId = request.OrgUnitId };
                await _unitOfWork.ApprovalProcessSettings.AddAsync(row);
            }
            else
            {
                if (request.ExpectedVersion != row.Version) throw new DuplicateNameException(ApprovalMessages.StaleDefinition);
                row.Version++;
                row.UpdatedDate = DateTime.UtcNow;
            }
            row.Mode = request.Mode;
            row.EnabledFromYear = request.EnabledFromYear;
            row.EnabledFromMonth = request.EnabledFromMonth;
            row.EnabledToYear = request.EnabledToYear;
            row.EnabledToMonth = request.EnabledToMonth;

            await _audit.RecordConfigurationAsync(ApprovalAuditActions.EntitySetting, row.Id.ToString(), ApprovalAuditActions.ModeChanged,
                string.Format(ApprovalMessages.AuditModeChanged, process.DisplayName, request.OrgUnitId == null ? ApprovalMessages.AuditScopeTenant : ApprovalMessages.AuditScopeUnit, request.Mode),
                before, request.Mode.ToString(), null, cancellationToken);
            await _unitOfWork.CompleteAsync();
            return new SetApprovalProcessModeResult { Id = row.Id, Version = row.Version };
        }
    }
}
