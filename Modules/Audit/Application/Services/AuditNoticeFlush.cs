using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using BuildingBlocks.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Modules.Audit.Application.Messages;
using Modules.Organization.Contracts;

namespace Modules.Audit.Application.Services
{
    /// <summary>
    /// Runs right before the unit of work saves: tells each employee who has a login (and did not make the change) in the
    /// app, once per request however many changes concern them. The services it needs are resolved here, not injected,
    /// because the unit of work itself receives the commit checks and they must not need it back.
    /// </summary>
    public sealed class AuditNoticeFlush : ICommitCheck
    {
        private readonly AuditNoticeQueue _queue;
        private readonly IServiceProvider _services;

        public AuditNoticeFlush(AuditNoticeQueue queue, IServiceProvider services)
        {
            _queue = queue;
            _services = services;
        }

        public async Task EnsureCanCommitAsync(CancellationToken cancellationToken = default)
        {
            if (_queue.Pending.Count == 0) return;
            var batch = _queue.Pending.ToList();
            _queue.Pending.Clear();

            var user = await _services.GetRequiredService<ICurrentUserService>().GetAsync(cancellationToken);
            var employees = _services.GetRequiredService<IEmployeeAssignmentSource>();
            var notifications = _services.GetRequiredService<INotificationService>();
            var people = (await employees.GetEmployeesAsync(batch.Select(p => p.EmployeeId).Distinct().ToList(), cancellationToken))
                .Where(e => e.UserId.HasValue && e.UserId != user.UserId && e.IsActive)
                .ToDictionary(e => e.Id);

            foreach (var group in batch.Where(p => people.ContainsKey(p.EmployeeId)).GroupBy(p => p.EmployeeId))
            {
                var person = people[group.Key];
                var notices = group.Select(g => g.Notice).DistinctBy(n => (n.Title, n.Message)).ToList();
                var first = notices[0];
                var message = notices.Count == 1 ? first.Message : string.Format(AuditMessages.MergedNotice, notices.Count);
                var recipient = new DirectoryUser(person.UserId!.Value, person.FullName, string.Empty, person.FullName);
                // In the app only: these are working notices; email stays for the important events (pay, locking).
                await notifications.NotifyAsync(new[] { recipient },
                    new NotificationMessage(first.Type, first.Title, message, SendEmail: false, TargetRoute: first.TargetRoute, TargetQuery: first.TargetQuery),
                    cancellationToken);
            }
        }
    }
}
