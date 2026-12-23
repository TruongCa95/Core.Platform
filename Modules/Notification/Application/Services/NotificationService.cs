using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Domain.Entities.TimeSheet;
using Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace Modules.Notification.Application.Services
{
    public sealed class NotificationService : INotificationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailSender _email;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(IUnitOfWork unitOfWork, IEmailSender email, ILogger<NotificationService> logger)
        {
            _unitOfWork = unitOfWork;
            _email = email;
            _logger = logger;
        }

        /// <summary>
        /// Stages the in-app notifications (saved by the caller's <see cref="IUnitOfWork.CompleteAsync"/>, together with
        /// the operation they announce) and sends the emails once that save has succeeded.
        /// </summary>
        public async Task NotifyAsync(IEnumerable<DirectoryUser> recipients, NotificationMessage message, CancellationToken cancellationToken = default)
        {
            var distinct = recipients.GroupBy(r => r.Id).Select(g => g.First()).ToList();
            if (distinct.Count == 0) return;

            var rows = distinct.Select(r => new AppNotification
            {
                RecipientUserId = r.Id,
                Type = message.Type,
                Title = message.Title,
                Message = message.Message,
                Year = message.Year,
                Month = message.Month,
                TeacherId = message.TeacherId,
                AnnouncementId = message.AnnouncementId,
                TargetRoute = message.TargetRoute,
                TargetQuery = message.TargetQuery,
            }).ToList();
            await _unitOfWork.Notifications.AddRangeAsync(rows);

            if (!message.SendEmail) return;

            // Mail is a courtesy copy and can be slow for a big audience, so it goes out in the background after the
            // request has finished. The sender only needs configuration and a logger, so it outlives the request scope.
            var mails = distinct.Where(r => !string.IsNullOrWhiteSpace(r.Email)).Select(r => (r.Username, r.Email)).ToList();
            if (mails.Count == 0) return;

            var sender = _email;
            var logger = _logger;
            // The mail waits for the unit of work to save, and is never sent when the operation is not saved.
            _unitOfWork.AfterCommit(() =>
            {
                _ = Task.Run(async () =>
                {
                    foreach (var (username, address) in mails)
                    {
                        try
                        {
                            await sender.SendAsync(address, message.Title, message.Message, message.IsHtml);
                        }
                        catch (Exception ex)
                        {
                            logger.LogError(ex, "Could not email notification to {User}.", username);
                        }
                    }
                });
                return Task.CompletedTask;
            });
        }
    }
}
