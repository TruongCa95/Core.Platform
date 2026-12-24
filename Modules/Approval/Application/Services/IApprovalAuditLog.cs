using Domain.Entities.Approval;
using Domain.Enums;

namespace Modules.Approval.Application.Services
{
    /// <summary>Words every approval change for the audit trail (<see cref="BuildingBlocks.Audit.IAuditTrail"/>); stages the line only.</summary>
    public interface IApprovalAuditLog
    {
        /// <summary>One line for a request. The line's unit is the instance's single unit; several or none give no unit (tenant-wide readers only).</summary>
        Task RecordInstanceAsync(ApprovalInstance instance, string action, string levelLabel, ApprovalInstanceStatus? from, ApprovalInstanceStatus? to,
            string? reason, CancellationToken cancellationToken = default);

        /// <summary>One line for a definition or a setting (tenant-wide, no unit).</summary>
        Task RecordConfigurationAsync(string entityType, string entityKey, string action, string summary, string? before, string? after, string? reason,
            CancellationToken cancellationToken = default);
    }
}
