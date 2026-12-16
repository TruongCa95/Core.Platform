using BuildingBlocks.Identity;
using Domain.Entities.TimeSheet;
using Modules.Notification.Application.Commands.CreateAnnouncement;
using Modules.Notification.Application.Commands.MarkAllNotificationsRead;
using Modules.Notification.Application.Commands.MarkNotificationRead;
using Modules.Notification.Application.Queries.GetMyNotifications;
using Modules.Notification.Application.Validators;
using Modules.Notification.Contracts;
using TimeSheetManagement.Tests.Payroll;
using Xunit;

namespace TimeSheetManagement.Tests
{
    public class NotificationHandlerTests
    {
        private static readonly Guid Me = Guid.NewGuid();
        private readonly PayrollUnitOfWork _uow = new();
        private readonly CurrentUserStub _currentUser = new();

        private AppNotification Add(Guid recipient, bool read = false)
        {
            var row = new AppNotification { RecipientUserId = recipient, Type = "X", Title = "t", Message = "m", IsRead = read, CreatedDate = DateTime.UtcNow };
            _uow.Notifications.As().Items.Add(row);
            return row;
        }

        [Fact]
        public async Task OnlyTheCallersOwnNotificationsAreListedAndCounted()
        {
            Add(Me);
            Add(Me, read: true);
            Add(Guid.NewGuid());

            var list = await new GetMyNotificationsQueryHandler(_uow, _currentUser).Handle(new GetMyNotificationsQuery(), default);

            Assert.Equal(2, list.Items.Count);
            Assert.Equal(1, list.UnreadCount);
        }

        [Fact]
        public async Task SomeoneElsesNotificationCannotBeMarkedRead()
        {
            var other = Add(Guid.NewGuid());
            var mine = Add(Me);
            var handler = new MarkNotificationReadCommandHandler(_uow, _currentUser);

            Assert.False(await handler.Handle(new MarkNotificationReadCommand(other.Id), default));
            Assert.True(await handler.Handle(new MarkNotificationReadCommand(mine.Id), default));
            Assert.False(other.IsRead);
            Assert.True(mine.IsRead);
        }

        [Fact]
        public async Task MarkAllReadTouchesOnlyTheCallersUnread()
        {
            Add(Me);
            Add(Me);
            var other = Add(Guid.NewGuid());

            Assert.Equal(2, await new MarkAllNotificationsReadCommandHandler(_uow, _currentUser).Handle(new MarkAllNotificationsReadCommand(), default));
            Assert.False(other.IsRead);
        }

        [Theory]
        [InlineData("", "<p>x</p>", "All")]
        [InlineData("Tiêu đề", "", "All")]
        [InlineData("Tiêu đề", "<p>x</p>", "Everyone")]
        public void AnAnnouncementNeedsATitleAMessageAndAKnownAudience(string title, string message, string audience)
        {
            var result = new CreateAnnouncementCommandValidator().Validate(new CreateAnnouncementCommand
            {
                Title = title, Message = message, Audience = new AudienceDto(audience, null, null),
            });
            Assert.False(result.IsValid);
        }

        [Fact]
        public void AValidAnnouncementPassesTheValidator()
        {
            var result = new CreateAnnouncementCommandValidator().Validate(new CreateAnnouncementCommand
            {
                Title = "Nghỉ lễ", Message = "<p>Nghỉ ngày 1/1</p>", Audience = new AudienceDto("roles", new[] { "TEACHER" }, null),
            });
            Assert.True(result.IsValid);
        }

        private sealed class CurrentUserStub : ICurrentUserService
        {
            public Task<CurrentUser> GetAsync(CancellationToken cancellationToken = default) =>
                Task.FromResult(new CurrentUser(Me, "me", "tenant", "me@x"));
        }
    }
}
