using BuildingBlocks.Identity;
using BuildingBlocks.Messages;
using BuildingBlocks.Models;
using BuildingBlocks.Notifications;
using Domain.Entities.Approval;
using Modules.Approval.Application.Messages;
using Modules.Approval.Authorization;

namespace Modules.Approval.Application.Services
{
    /// <inheritdoc />
    public sealed class ApprovalNotifier : IApprovalNotifier
    {
        private readonly INotificationService _notifications;
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;

        public ApprovalNotifier(INotificationService notifications, IUserDirectory directory, ITenantContext tenant)
        {
            _notifications = notifications;
            _directory = directory;
            _tenant = tenant;
        }

        private string TenantId => string.IsNullOrWhiteSpace(_tenant.TenantId) ? throw new ArgumentException(SharedMessages.TenantUnknown) : _tenant.TenantId;

        private static NotificationMessage Message(ApprovalInstance instance, string type, string title, string body) =>
            new(type, title, body, instance.Year, instance.Month, SendEmail: false,
                TargetRoute: ApprovalNoticeTypes.TargetRoute, TargetQuery: $"id={instance.Id:D}");

        private static string Name(ApprovalInstance instance) => ApprovalSnapshotJson.ReadName(instance.SnapshotJson);

        public async Task NotifyTaskAssignedAsync(ApprovalInstance instance, ApprovalTask task, IReadOnlyCollection<ApprovalTaskCandidate> candidates, Guid? actorUserId,
            CancellationToken cancellationToken = default)
        {
            var due = candidates.Where(c => c.IsCurrent && c.NotifiedAt == null && c.UserId != actorUserId).ToList();
            if (due.Count == 0) return;
            var users = await _directory.GetByIdsAsync(TenantId, due.Select(c => c.UserId).ToList(), cancellationToken);
            var known = users.Select(u => u.Id).ToHashSet();
            await _notifications.NotifyAsync(users, Message(instance, ApprovalNoticeTypes.TaskAssigned,
                string.Format(ApprovalMessages.NoticeTaskAssignedTitle, task.LevelLabel),
                string.Format(ApprovalMessages.NoticeTaskAssignedBody, Name(instance), instance.Month, instance.Year, task.LevelLabel)), cancellationToken);
            var now = DateTime.UtcNow;
            foreach (var candidate in due.Where(c => known.Contains(c.UserId))) candidate.NotifiedAt = now;
        }

        public async Task NotifyRejectedAsync(ApprovalInstance instance, string levelLabel, string reason, Guid? actorUserId, CancellationToken cancellationToken = default)
        {
            var ids = new[] { instance.SubjectUserId, instance.SubmittedOnBehalf ? instance.SubmittedByUserId : (Guid?)null }
                .Where(id => id.HasValue && id != actorUserId).Select(id => id!.Value).Distinct().ToList();
            if (ids.Count == 0) return;
            var users = await _directory.GetByIdsAsync(TenantId, ids, cancellationToken);
            await _notifications.NotifyAsync(users, Message(instance, ApprovalNoticeTypes.Rejected,
                string.Format(ApprovalMessages.NoticeRejectedTitle, instance.Month, instance.Year),
                string.Format(ApprovalMessages.NoticeRejectedBody, Name(instance), instance.Month, instance.Year, levelLabel, reason)), cancellationToken);
        }

        public async Task NotifyNeedsAssignmentAsync(ApprovalInstance instance, ApprovalTask task, CancellationToken cancellationToken = default)
        {
            var managers = await ManagersAsync(cancellationToken);
            await _notifications.NotifyAsync(managers, Message(instance, ApprovalNoticeTypes.NeedsAssignment,
                string.Format(ApprovalMessages.NoticeNeedsAssignmentTitle, task.LevelLabel),
                string.Format(ApprovalMessages.NoticeNeedsAssignmentBody, Name(instance), instance.Month, instance.Year, task.LevelLabel)), cancellationToken);
        }

        public async Task NotifyApplyFailedAsync(ApprovalInstance instance, string? reason, CancellationToken cancellationToken = default)
        {
            var managers = await ManagersAsync(cancellationToken);
            await _notifications.NotifyAsync(managers, Message(instance, ApprovalNoticeTypes.ApplyFailed,
                ApprovalMessages.NoticeApplyFailedTitle,
                string.Format(ApprovalMessages.NoticeApplyFailedBody, Name(instance), instance.Month, instance.Year, reason ?? string.Empty)), cancellationToken);
        }

        public async Task NotifySubmittedOnBehalfAsync(ApprovalInstance instance, CancellationToken cancellationToken = default)
        {
            if (instance.SubjectUserId is not { } subject || subject == instance.SubmittedByUserId) return;
            var users = await _directory.GetByIdsAsync(TenantId, new[] { subject }, cancellationToken);
            await _notifications.NotifyAsync(users, Message(instance, ApprovalNoticeTypes.SubmittedOnBehalf,
                ApprovalMessages.NoticeSubmittedOnBehalfTitle,
                string.Format(ApprovalMessages.NoticeSubmittedOnBehalfBody, instance.Month, instance.Year)), cancellationToken);
        }

        /// <summary>Tenant-wide holders only (a unit-held permission is not "everywhere"); administrators are not added.</summary>
        private Task<IReadOnlyList<DirectoryUser>> ManagersAsync(CancellationToken cancellationToken) =>
            _directory.GetByPermissionAsync(TenantId, ApprovalAuthorizationCatalog.TaskManage, includeAdministrators: false, cancellationToken);
    }
}
