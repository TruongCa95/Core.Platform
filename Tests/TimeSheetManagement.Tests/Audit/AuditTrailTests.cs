using BuildingBlocks.Audit;
using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Microsoft.Extensions.DependencyInjection;
using Modules.Audit.Application.Services;
using Modules.Organization.Contracts;
using TimeSheetManagement.Tests.Payroll;
using Xunit;

namespace TimeSheetManagement.Tests.Audit;

/// <summary>The audit trail writes one line per change and tells each concerned employee once, never the person who made the change.</summary>
public class AuditTrailTests
{
    private static readonly Guid Actor = Guid.NewGuid();
    private readonly PayrollUnitOfWork _uow = new();
    private readonly Notifier _notifier = new();
    private readonly Staff _staff = new();
    private readonly AuditNoticeQueue _queue = new();

    private AuditTrail Trail() => new(_uow, new CurrentUserStub(), _queue);

    private async Task CommitAsync()
    {
        var services = new ServiceCollection()
            .AddSingleton<ICurrentUserService>(new CurrentUserStub())
            .AddSingleton<IEmployeeAssignmentSource>(_staff)
            .AddSingleton<INotificationService>(_notifier)
            .BuildServiceProvider();
        await new AuditNoticeFlush(_queue, services).EnsureCanCommitAsync();
    }

    private static AuditRecord Change(Guid? employee, string detail, Guid? other = null) => new(
        "WORK_SCHEDULE", "WorkScheduleRule", "key", "RuleCreated", "Tạo quy tắc lặp", Guid.NewGuid(), employee, null, detail, "lý do",
        new AuditNotice("T", "Lịch làm của bạn có thay đổi", detail, "/work-schedule", "tab=mine"), other is { } o ? new[] { o } : null);

    [Fact]
    public async Task OneLinePerChangeWithTheActorAndTheUnit()
    {
        await Trail().RecordAsync(Change(null, "a"));

        var line = Assert.Single(_uow.AuditEntries.As().Items);
        Assert.Equal("WORK_SCHEDULE", line.Module);
        Assert.Equal("RuleCreated", line.Action);
        Assert.Equal(Actor, line.ActorUserId);
        Assert.Equal("manager", line.ActorName);
        Assert.NotNull(line.OrgUnitId);
    }

    [Fact]
    public async Task LongTextIsCut()
    {
        await Trail().RecordAsync(Change(null, new string('x', 5000)));

        Assert.Equal(2000, Assert.Single(_uow.AuditEntries.As().Items).After!.Length);
    }

    [Fact]
    public async Task AnEmployeeWithALoginIsToldOnceHoweverManyChanges()
    {
        var anna = _staff.Add(hasLogin: true);
        var trail = Trail();
        await trail.RecordAsync(Change(anna, "một"));
        await trail.RecordAsync(Change(anna, "hai"));
        await CommitAsync();

        var sent = Assert.Single(_notifier.Sent);
        Assert.Contains("2", sent.Message.Message);
        Assert.Equal("/work-schedule", sent.Message.TargetRoute);
        Assert.Equal("tab=mine", sent.Message.TargetQuery);
        Assert.False(sent.Message.SendEmail);
    }

    [Fact]
    public async Task OneChangeKeepsItsOwnText()
    {
        var anna = _staff.Add(hasLogin: true);
        await Trail().RecordAsync(Change(anna, "chỉ một"));
        await CommitAsync();

        Assert.Equal("chỉ một", Assert.Single(_notifier.Sent).Message.Message);
    }

    [Fact]
    public async Task AnEmployeeWithoutALoginIsNotToldButTheLineIsKept()
    {
        var bob = _staff.Add(hasLogin: false);
        await Trail().RecordAsync(Change(bob, "x"));
        await CommitAsync();

        Assert.Empty(_notifier.Sent);
        Assert.Single(_uow.AuditEntries.As().Items);
    }

    [Fact]
    public async Task NobodyIsToldAboutTheirOwnChange()
    {
        var me = _staff.Add(hasLogin: true, userId: Actor);
        await Trail().RecordAsync(Change(me, "x"));
        await CommitAsync();

        Assert.Empty(_notifier.Sent);
    }

    [Fact]
    public async Task TheOtherPersonOfAChangeIsToldToo()
    {
        var anna = _staff.Add(hasLogin: true);
        var cara = _staff.Add(hasLogin: true);
        await Trail().RecordAsync(Change(anna, "đổi người", other: cara));
        await CommitAsync();

        Assert.Equal(2, _notifier.Sent.Count);
    }

    [Fact]
    public async Task ARecordWithoutANoticeNotifiesNobody()
    {
        var anna = _staff.Add(hasLogin: true);
        await Trail().RecordAsync(Change(anna, "x") with { Notice = null });
        await CommitAsync();

        Assert.Empty(_notifier.Sent);
    }

    private sealed class CurrentUserStub : ICurrentUserService
    {
        public Task<CurrentUser> GetAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new CurrentUser(Actor, "manager", "tenant", "m@x"));
    }

    private sealed class Notifier : INotificationService
    {
        public readonly List<(DirectoryUser Recipient, NotificationMessage Message)> Sent = new();

        public Task NotifyAsync(IEnumerable<DirectoryUser> recipients, NotificationMessage message, CancellationToken cancellationToken = default)
        {
            Sent.AddRange(recipients.Select(r => (r, message)));
            return Task.CompletedTask;
        }
    }

    private sealed class Staff : IEmployeeAssignmentSource
    {
        private readonly List<EmployeeSummary> _people = new();

        public Guid Add(bool hasLogin, Guid? userId = null)
        {
            var id = Guid.NewGuid();
            _people.Add(new EmployeeSummary(id, "NV" + _people.Count, "Người " + _people.Count, hasLogin ? userId ?? Guid.NewGuid() : null, true));
            return id;
        }

        public Task<IReadOnlyList<EmployeeSummary>> GetEmployeesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<EmployeeSummary>>(_people.Where(p => ids.Contains(p.Id)).ToList());
        public Task<EmployeeSummary?> FindByUserAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult<EmployeeSummary?>(null);
        public Task<IReadOnlyList<PositionSummary>> GetPositionsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PositionSummary>>(Array.Empty<PositionSummary>());
        public Task<IReadOnlyList<AssignmentSummary>> GetAssignmentsAsync(IReadOnlyCollection<Guid> employeeIds, DateTime from, DateTime to,
            CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<AssignmentSummary>>(Array.Empty<AssignmentSummary>());
    }
}
