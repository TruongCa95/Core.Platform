using System.Data;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Helpers;
using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Entities.WorkSchedule;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Contracts;
using Modules.Audit.Application.Services;
using Modules.WorkSchedule.Application.Commands.CancelWorkOccurrence;
using Modules.WorkSchedule.Application.Commands.CreateWorkRule;
using Modules.WorkSchedule.Application.Commands.SubstituteWorkOccurrence;
using Modules.WorkSchedule.Application.Commands.UpdateWorkRule;
using Modules.WorkSchedule.Application.Services;
using Modules.WorkSchedule.Authorization;
using Modules.WorkSchedule.Contracts;
using TimeSheetManagement.Tests.Payroll;
using Xunit;

namespace TimeSheetManagement.Tests.WorkSchedule;

/// <summary>Handlers of the work schedule on in-memory repositories: overlap, idempotence, substitution, edit-from-a-date, scope, locks, the past.</summary>
public class WorkScheduleHandlerTests
{
    private static readonly Guid Unit = Guid.NewGuid();
    private static readonly Guid OtherUnit = Guid.NewGuid();
    private static readonly Guid Position = Guid.NewGuid();
    private static readonly Guid An = Guid.NewGuid();
    private static readonly Guid Binh = Guid.NewGuid();

    private readonly PayrollUnitOfWork _uow = new();
    private readonly FakeEmployees _employees = new();
    private readonly FakeAttendance _attendance = new();
    private readonly FakePermissions _permissions = new();
    private readonly WorkShift _morning;
    private readonly WorkShift _noon;
    // The Monday after next: always in the future, so no test touches the "past" rules unless it means to.
    private readonly DateTime _monday = NextMonday(VietnamTime.Today.AddDays(7));

    public WorkScheduleHandlerTests()
    {
        _morning = Shift("M", "08:00", "12:00");
        _noon = Shift("N", "11:00", "15:00");
        _employees.Positions.Add(new PositionSummary(Position, "P", "Lễ tân", true, false));
        _employees.Add(An, "An", Unit);
        _employees.Add(Binh, "Bình", Unit);
    }

    private static DateTime NextMonday(DateTime from)
    {
        var day = from.Date;
        while (day.DayOfWeek != DayOfWeek.Monday) day = day.AddDays(1);
        return day;
    }

    private WorkShift Shift(string code, string start, string end)
    {
        var shift = new WorkShift { Code = code, Name = code, StartTime = TimeSpan.Parse(start), EndTime = TimeSpan.Parse(end), TimeZoneId = "Asia/Ho_Chi_Minh" };
        _uow.WorkShifts.As().Items.Add(shift);
        return shift;
    }

    private (CreateWorkRuleCommandHandler Create, CancelWorkOccurrenceCommandHandler Cancel, SubstituteWorkOccurrenceCommandHandler Substitute,
        UpdateWorkRuleCommandHandler Update) Handlers()
    {
        var calculator = new WorkScheduleCalculator();
        var reader = new WorkScheduleReader(_uow, calculator);
        var references = new WorkReferenceChecker(_uow, _employees, new NoUnits(), new Tenant());
        var overlap = new WorkOverlapGuard(_uow, reader, calculator);
        var changes = new WorkChangeGuard(_permissions, _attendance, reader, calculator);
        var log = new WorkScheduleLog(new AuditTrail(_uow, new CurrentUserStub(), new AuditNoticeQueue()));
        var resolver = new WorkOccurrenceResolver(_uow, calculator);
        return (new CreateWorkRuleCommandHandler(_uow, references, calculator, overlap, changes, log),
            new CancelWorkOccurrenceCommandHandler(_uow, resolver, changes, log, _employees),
            new SubstituteWorkOccurrenceCommandHandler(_uow, resolver, references, overlap, changes, log, _employees),
            new UpdateWorkRuleCommandHandler(_uow, references, calculator, overlap, changes, new WorkRuleEditor(_uow), log));
    }

    private CreateWorkRuleCommand Rule(Guid employee, WorkShift shift, WorkDays days, DateTime? from = null, DateTime? to = null, UnitScope? scope = null) => new()
    {
        EmployeeId = employee, WorkShiftId = shift.Id, OrgUnitId = Unit, PositionId = Position, DaysOfWeek = (int)days,
        EffectiveFrom = from ?? _monday, EffectiveTo = to ?? (from ?? _monday).AddDays(27), Scope = scope ?? UnitScope.All
    };

    private async Task<Guid> CreateAsync(Guid employee, WorkShift shift, WorkDays days = WorkDays.Monday | WorkDays.Wednesday)
    {
        var result = await Handlers().Create.Handle(Rule(employee, shift, days), default);
        return result.Id;
    }

    private IEnumerable<WorkScheduleRule> Rules() => _uow.WorkScheduleRules.As().Items;

    [Fact]
    public async Task ARuleIsSavedAndLogged()
    {
        await CreateAsync(An, _morning);

        var rule = Assert.Single(Rules());
        Assert.Equal("M", rule.ShiftName);   // the shift's hours are copied onto the rule
        Assert.Equal(nameof(WorkScheduleAction.RuleCreated), Assert.Single(_uow.AuditEntries.As().Items).Action);
        Assert.Equal(1, _uow.Completed);
    }

    [Fact]
    public async Task APersonCannotWorkTwoOverlappingShifts()
    {
        await CreateAsync(An, _morning);

        await Assert.ThrowsAsync<DuplicateNameException>(() => CreateAsync(An, _noon));
        Assert.Single(Rules());
        // Someone else may work the same hours; the same person may work another weekday.
        await CreateAsync(Binh, _noon);
        await Handlers().Create.Handle(Rule(An, _noon, WorkDays.Tuesday), default);
    }

    [Fact]
    public async Task ARuleNeedsTheAssignmentOfThePersonToThePositionAtTheUnit()
    {
        var stranger = Guid.NewGuid();
        _employees.Add(stranger, "Chi", OtherUnit);

        await Assert.ThrowsAsync<ArgumentException>(() => CreateAsync(stranger, _morning));
        Assert.Empty(Rules());
    }

    [Fact]
    public async Task ARuleOutsideTheCallersScopeIsRefused()
    {
        var command = Rule(An, _morning, WorkDays.Monday, scope: UnitScope.Of(new[] { OtherUnit }));

        await Assert.ThrowsAsync<OperationNotAllowedException>(() => Handlers().Create.Handle(command, default));
        Assert.Empty(Rules());
    }

    [Fact]
    public async Task CancellingASessionIsIdempotent()
    {
        var ruleId = await CreateAsync(An, _morning);
        var key = new WorkScheduleCalculator().RuleKey(ruleId, _monday);
        var cancel = new CancelWorkOccurrenceCommand { SourceKey = key, Reason = "Nghỉ", Scope = UnitScope.All };

        await Handlers().Cancel.Handle(cancel, default);
        var logs = _uow.AuditEntries.As().Items.Count;
        await Handlers().Cancel.Handle(cancel, default);

        var entry = Assert.Single(_uow.WorkScheduleEntries.As().Items);
        Assert.Equal(WorkEntryStatus.Cancelled, entry.Status);
        Assert.Equal(logs, _uow.AuditEntries.As().Items.Count);   // the second call logs nothing
    }

    [Fact]
    public async Task ASessionOutsideTheScopeIsNotFound()
    {
        var ruleId = await CreateAsync(An, _morning);
        var key = new WorkScheduleCalculator().RuleKey(ruleId, _monday);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => Handlers().Cancel.Handle(
            new CancelWorkOccurrenceCommand { SourceKey = key, Reason = "x", Scope = UnitScope.Of(new[] { OtherUnit }) }, default));
    }

    [Fact]
    public async Task SubstitutingKeepsTheSourceKeyAndRemembersWhoItWasFor()
    {
        var ruleId = await CreateAsync(An, _morning);
        var key = new WorkScheduleCalculator().RuleKey(ruleId, _monday);

        await Handlers().Substitute.Handle(new SubstituteWorkOccurrenceCommand { SourceKey = key, EmployeeId = Binh, Reason = "Đổi", Scope = UnitScope.All }, default);

        var entry = Assert.Single(_uow.WorkScheduleEntries.As().Items);
        Assert.Equal(key, entry.SourceKey);
        Assert.Equal(Binh, entry.EmployeeId);
        Assert.Equal(An, entry.SubstitutedFromEmployeeId);
    }

    [Fact]
    public async Task ASubstituteWhoAlreadyWorksThatTimeIsRefused()
    {
        var ruleId = await CreateAsync(An, _morning);
        await CreateAsync(Binh, _noon);
        var key = new WorkScheduleCalculator().RuleKey(ruleId, _monday);

        await Assert.ThrowsAsync<DuplicateNameException>(() => Handlers().Substitute.Handle(
            new SubstituteWorkOccurrenceCommand { SourceKey = key, EmployeeId = Binh, Reason = "Đổi", Scope = UnitScope.All }, default));
        Assert.Empty(_uow.WorkScheduleEntries.As().Items);
    }

    [Fact]
    public async Task EditingFromADateEndsTheOldRuleAndStartsANewOne()
    {
        var ruleId = await CreateAsync(An, _morning);
        var from = _monday.AddDays(14);
        var update = new UpdateWorkRuleCommand
        {
            Id = ruleId, Version = 1, ApplyFrom = from, EmployeeId = An, WorkShiftId = _noon.Id, OrgUnitId = Unit, PositionId = Position,
            DaysOfWeek = (int)(WorkDays.Monday | WorkDays.Wednesday), EffectiveTo = _monday.AddDays(27), Scope = UnitScope.All
        };

        await Handlers().Update.Handle(update, default);

        var old = Rules().Single(r => r.Id == ruleId);
        var next = Rules().Single(r => r.Id != ruleId);
        Assert.Equal(from.AddDays(-1), old.EffectiveTo);
        Assert.Equal(from, next.EffectiveFrom);
        Assert.Equal("N", next.ShiftName);
        Assert.Equal("M", old.ShiftName);   // earlier sessions keep their hours
    }

    [Fact]
    public async Task ARuleChangedBySomeoneElseIsRefused()
    {
        var ruleId = await CreateAsync(An, _morning);
        var update = new UpdateWorkRuleCommand
        {
            Id = ruleId, Version = 99, ApplyFrom = _monday, EmployeeId = An, WorkShiftId = _morning.Id, OrgUnitId = Unit, PositionId = Position,
            DaysOfWeek = (int)WorkDays.Monday, Scope = UnitScope.All
        };

        await Assert.ThrowsAsync<DuplicateNameException>(() => Handlers().Update.Handle(update, default));
    }

    [Fact]
    public async Task ALockedSessionCannotBeCancelled()
    {
        var ruleId = await CreateAsync(An, _morning);
        var key = new WorkScheduleCalculator().RuleKey(ruleId, _monday);
        _attendance.Locked.Add(key);

        await Assert.ThrowsAsync<DuplicateNameException>(() => Handlers().Cancel.Handle(
            new CancelWorkOccurrenceCommand { SourceKey = key, Reason = "x", Scope = UnitScope.All }, default));
    }

    [Fact]
    public async Task ChangingThePastNeedsThePermissionAndAReason()
    {
        var past = NextMonday(VietnamTime.Today.AddDays(-21));
        var command = Rule(An, _morning, WorkDays.Monday, from: past, to: past.AddDays(6));

        _permissions.EditPast = UnitScope.None;
        await Assert.ThrowsAsync<OperationNotAllowedException>(() => Handlers().Create.Handle(command, default));

        _permissions.EditPast = UnitScope.All;
        await Assert.ThrowsAsync<ArgumentException>(() => Handlers().Create.Handle(command, default));   // no reason

        command.Reason = "Bổ sung ca đã làm";
        await Handlers().Create.Handle(command, default);
        Assert.Single(Rules());
    }

    // ---- Doubles --------------------------------------------------------------------------------------------

    private sealed class FakeEmployees : IEmployeeAssignmentSource
    {
        public readonly List<PositionSummary> Positions = new();
        private readonly List<EmployeeSummary> _people = new();
        private readonly List<AssignmentSummary> _assignments = new();

        public void Add(Guid id, string name, Guid unit)
        {
            _people.Add(new EmployeeSummary(id, name, name, null, true));
            _assignments.Add(new AssignmentSummary(id, unit, Position, new DateTime(2020, 1, 1), null));
        }

        public Task<IReadOnlyList<EmployeeSummary>> GetEmployeesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<EmployeeSummary>>(_people.Where(p => ids.Contains(p.Id)).ToList());
        public Task<EmployeeSummary?> FindByUserAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult<EmployeeSummary?>(null);
        public Task<IReadOnlyList<PositionSummary>> GetPositionsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PositionSummary>>(Positions.Where(p => ids.Contains(p.Id)).ToList());
        public Task<IReadOnlyList<AssignmentSummary>> GetAssignmentsAsync(IReadOnlyCollection<Guid> employeeIds, DateTime from, DateTime to,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<AssignmentSummary>>(_assignments.Where(a => employeeIds.Contains(a.EmployeeId)).ToList());
    }

    private sealed class FakeAttendance : IWorkAttendanceLock
    {
        public readonly HashSet<string> Locked = new();
        public Task<bool> IsLockedAsync(string sourceKey, CancellationToken cancellationToken = default) => Task.FromResult(Locked.Contains(sourceKey));
    }

    private sealed class FakePermissions : IPermissionService
    {
        public UnitScope EditPast = UnitScope.All;
        public Task<bool> HasAsync(string permission, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task EnsureAsync(string permission, string deniedMessage, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<(IReadOnlyList<string> Permissions, long Version)> GetEffectiveAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<(IReadOnlyList<string>, long)>((Array.Empty<string>(), 1));
        public Task<UnitScope> GetScopeAsync(string permission, CancellationToken cancellationToken = default) =>
            Task.FromResult(permission == WorkScheduleAuthorizationCatalog.EditPast ? EditPast : UnitScope.All);
    }

    private sealed class CurrentUserStub : ICurrentUserService
    {
        public Task<CurrentUser> GetAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new CurrentUser(Guid.NewGuid(), "manager", "tenant", "m@x"));
    }

    private sealed class Tenant : ITenantContext
    {
        public string? TenantId { get; set; } = "tenant";
    }

    private sealed class NoUnits : IUserDirectory
    {
        public Task<IReadOnlyList<DirectoryOrgUnit>> GetOrgUnitsAsync(string tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DirectoryOrgUnit>>(Array.Empty<DirectoryOrgUnit>());
        public Task<DirectoryUser?> FindByIdAsync(string tenantId, Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<DirectoryUser>> GetAllAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<DirectoryUser>> GetByIdsAsync(string tenantId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<DirectoryRole>> GetRolesAsync(string tenantId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<DirectoryUser>> GetByPermissionAsync(string tenantId, string permission, bool includeAdministrators, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<DirectoryUser>> GetByRolesAsync(string tenantId, IReadOnlyCollection<string> roleCodes, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}

internal static class ListRepositoryExtensions
{
    /// <summary>The in-memory list behind a repository of the test unit of work.</summary>
    public static ListRepository<T> As<T>(this Domain.Repositories.IRepository<T> repository) where T : Domain.Entities.BaseEntity => (ListRepository<T>)repository;
}
