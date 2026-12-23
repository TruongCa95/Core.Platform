using BuildingBlocks.Audit;

namespace Modules.Audit.Application.Services
{
    /// <summary>Notices collected during one request, sent right before the save by <see cref="AuditNoticeFlush"/>. Scoped; holds no services.</summary>
    public sealed class AuditNoticeQueue
    {
        public List<(Guid EmployeeId, AuditNotice Notice)> Pending { get; } = new();
    }
}
