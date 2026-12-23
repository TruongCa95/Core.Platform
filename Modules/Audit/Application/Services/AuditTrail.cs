using BuildingBlocks.Audit;
using BuildingBlocks.Identity;
using Domain.Entities.Audit;
using Domain.Repositories;
using Modules.Audit.Application.Messages;

namespace Modules.Audit.Application.Services
{
    /// <summary>Stages audit lines in the request's unit of work and queues the notices for the employees they concern.</summary>
    public sealed class AuditTrail : IAuditTrail
    {
        private const int MaxText = 2000;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly AuditNoticeQueue _queue;

        public AuditTrail(IUnitOfWork unitOfWork, ICurrentUserService currentUser, AuditNoticeQueue queue)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _queue = queue;
        }

        public async Task RecordAsync(AuditRecord record, CancellationToken cancellationToken = default)
        {
            var user = await _currentUser.GetAsync(cancellationToken);
            await _unitOfWork.AuditEntries.AddAsync(new AuditEntry
            {
                OccurredAtUtc = DateTime.UtcNow,
                ActorUserId = user.UserId,
                ActorName = string.IsNullOrWhiteSpace(user.Username) ? AuditMessages.UnknownActor : user.Username,
                Module = record.Module,
                EntityType = record.EntityType,
                EntityKey = record.EntityKey,
                Action = record.Action,
                Summary = Cut(record.Summary, 500) ?? string.Empty,
                Before = Cut(record.Before, MaxText),
                After = Cut(record.After, MaxText),
                Reason = Cut(record.Reason?.Trim(), 500),
                OrgUnitId = record.OrgUnitId,
                SubjectEmployeeId = record.SubjectEmployeeId
            });

            if (record.Notice is not { } notice) return;
            if (record.SubjectEmployeeId is { } subject) _queue.Pending.Add((subject, notice));
            foreach (var other in record.AlsoNotifyEmployeeIds ?? Array.Empty<Guid>()) _queue.Pending.Add((other, notice));
        }

        private static string? Cut(string? text, int max) => text is { Length: var length } && length > max ? text[..max] : text;
    }
}
