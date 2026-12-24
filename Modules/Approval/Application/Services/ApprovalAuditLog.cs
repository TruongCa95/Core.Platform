using BuildingBlocks.Audit;
using Domain.Entities.Approval;
using Domain.Enums;
using Modules.Approval.Application.Messages;
using Modules.Approval.Authorization;

namespace Modules.Approval.Application.Services
{
    /// <inheritdoc />
    public sealed class ApprovalAuditLog : IApprovalAuditLog
    {
        private readonly IAuditTrail _audit;

        public ApprovalAuditLog(IAuditTrail audit) => _audit = audit;

        public Task RecordInstanceAsync(ApprovalInstance instance, string action, string levelLabel, ApprovalInstanceStatus? from, ApprovalInstanceStatus? to,
            string? reason, CancellationToken cancellationToken = default)
        {
            // Name, month and level label only: no counts per center, no amounts.
            var summary = string.Format(ApprovalMessages.AuditInstanceSummary, ApprovalMessages.AuditActionText(action),
                ApprovalSnapshotJson.ReadName(instance.SnapshotJson), instance.Month, instance.Year, levelLabel);
            return _audit.RecordAsync(new AuditRecord(
                ApprovalAuthorizationCatalog.ModuleCode, ApprovalAuditActions.EntityInstance, instance.Id.ToString(), action, summary,
                OrgUnitId: instance.UnitCount == 1 ? instance.OrgUnitId : null, SubjectEmployeeId: instance.SubjectEmployeeId,
                Before: from?.ToString(), After: to?.ToString(), Reason: reason), cancellationToken);
        }

        public Task RecordConfigurationAsync(string entityType, string entityKey, string action, string summary, string? before, string? after, string? reason,
            CancellationToken cancellationToken = default) =>
            _audit.RecordAsync(new AuditRecord(ApprovalAuthorizationCatalog.ModuleCode, entityType, entityKey, action, summary,
                Before: before, After: after, Reason: reason), cancellationToken);
    }
}
