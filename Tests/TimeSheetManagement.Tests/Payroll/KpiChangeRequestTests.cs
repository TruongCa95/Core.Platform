using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Entities.Payroll;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Modules.Classroom.Application.Services;
using Modules.Payroll.Application.Commands.ApproveKpiChange;
using Modules.Payroll.Application.Commands.RejectKpiChange;
using Modules.Payroll.Application.Commands.RequestKpiChange;
using Modules.Payroll.Application.Services;
using Modules.Payroll.Application.Validators;
using Modules.Timesheet.Application.Services;
using Xunit;

namespace TimeSheetManagement.Tests.Payroll;

/// <summary>
/// A class's monthly KPI changes only through a request with a reason that someone else approves; until then the KPI
/// in force (read by timesheets and payroll) stays as it was.
/// </summary>
public class KpiChangeRequestTests
{
    private const int Year = 2026, Month = 11;
    private static readonly Guid Manager = Guid.Parse("11111111-0000-0000-0000-000000000001");
    private static readonly Guid Director = Guid.Parse("22222222-0000-0000-0000-000000000002");
    private static readonly Guid Teacher = Guid.Parse("33333333-0000-0000-0000-000000000003");

    private readonly PayrollUnitOfWork _uow = new();
    private readonly PayrollPaymentTests.FakeDirectory _directory = new();
    private readonly PayrollPaymentTests.FakeNotifications _notifications = new();
    private readonly SwitchableUser _user = new();

    private PayrollAuditLog Log(Guid by) => new(new Modules.Audit.Application.Services.AuditTrail(_uow, _user.As(by), new Modules.Audit.Application.Services.AuditNoticeQueue()));
    private readonly ClassRoom _class;

    public KpiChangeRequestTests()
    {
        _directory.Users[Manager] = new DirectoryUser(Manager, "manager", "m@x", "Quản lý");
        _class = new ClassRoom { ClassCode = "A", ClassName = "Lớp A", TeacherId = Teacher, Status = ClassRoomStatusEnums.Active };
        _uow.Classrooms.As().Items.Add(_class);
    }

    private PayrollTimesheetSource Sessions => new(_uow, new ClassroomQueries(_uow));

    private Task<Guid> Request(KiEnums kpi, string note = "Lớp tiến bộ rõ") =>
        new RequestKpiChangeCommandHandler(_uow, new ClassroomQueries(_uow), Sessions, _user.As(Manager), _directory, _notifications, new ClassUnitScope(new ClassroomQueries(_uow)), Log(Manager))
            .Handle(new RequestKpiChangeCommand { Scope = UnitScope.All, ClassroomId = _class.Id, Year = Year, Month = Month, KPI = kpi, Note = note }, default);

    private Task<bool> Approve(Guid id, Guid by) =>
        new ApproveKpiChangeCommandHandler(_uow, new ClassroomQueries(_uow), Sessions, _user.As(by), _directory, _notifications, new ClassUnitScope(new ClassroomQueries(_uow)), Log(by))
            .Handle(new ApproveKpiChangeCommand { Scope = UnitScope.All, Id = id }, default);

    private Task<bool> Reject(Guid id, Guid by, string note = "Chưa đủ căn cứ") =>
        new RejectKpiChangeCommandHandler(_uow, new ClassroomQueries(_uow), _user.As(by), _directory, _notifications, new ClassUnitScope(new ClassroomQueries(_uow)), Log(by))
            .Handle(new RejectKpiChangeCommand { Scope = UnitScope.All, Id = id, Note = note }, default);

    private KpiChangeRequest RequestOf(Guid id) => _uow.KpiChangeRequests.As().Items.Single(r => r.Id == id);
    private TeacherClassMonthlyKPI? KpiInForce() => _uow.TeacherClassMonthlyKPIs.As().Items.SingleOrDefault(k => k.ClassroomId == _class.Id);

    [Fact]
    public async Task ARequestChangesNothingUntilItIsApproved()
    {
        var id = await Request(KiEnums.A);

        Assert.Null(KpiInForce());
        Assert.Equal(KpiChangeRequestStatus.Pending, RequestOf(id).Status);
        Assert.Contains(_notifications.Sent, n => n.Type == "KPI_CHANGE_REQUESTED");

        await Approve(id, Director);

        Assert.Equal(KiEnums.A, KpiInForce()?.KPI);
        Assert.Equal((KpiChangeRequestStatus.Approved, "director"), (RequestOf(id).Status, RequestOf(id).ReviewedBy));
        // The requester hears back.
        Assert.Contains(_notifications.Sent, n => n.Type == "KPI_CHANGE_APPROVED" && n.Recipients.SequenceEqual(new[] { Manager }));
    }

    [Fact]
    public async Task NobodyApprovesTheirOwnRequest()
    {
        var id = await Request(KiEnums.A);

        await Assert.ThrowsAsync<OperationNotAllowedException>(() => Approve(id, Manager));
        await Assert.ThrowsAsync<OperationNotAllowedException>(() => Reject(id, Manager));
        Assert.Null(KpiInForce());
    }

    [Fact]
    public async Task ARejectedRequestLeavesTheKpiAsItWas()
    {
        _uow.TeacherClassMonthlyKPIs.As().Items.Add(new TeacherClassMonthlyKPI { ClassroomId = _class.Id, Year = Year, Month = Month, KPI = KiEnums.B });
        var id = await Request(KiEnums.D);

        await Reject(id, Director);

        Assert.Equal(KiEnums.B, KpiInForce()?.KPI);
        Assert.Equal((KpiChangeRequestStatus.Rejected, "Chưa đủ căn cứ"), (RequestOf(id).Status, RequestOf(id).ReviewNote));
        // A decided request cannot be decided again.
        await Assert.ThrowsAsync<ArgumentException>(() => Approve(id, Director));
    }

    [Fact]
    public async Task ANewRequestReplacesTheOneStillWaiting()
    {
        var first = await Request(KiEnums.A);
        var second = await Request(KiEnums.APlus);

        Assert.Equal(KpiChangeRequestStatus.Superseded, RequestOf(first).Status);
        await Assert.ThrowsAsync<ArgumentException>(() => Approve(first, Director));
        await Approve(second, Director);
        Assert.Equal(KiEnums.APlus, KpiInForce()?.KPI);
    }

    [Fact]
    public async Task ALockedMonthKeepsItsKpi()
    {
        var id = await Request(KiEnums.A);
        _uow.Periods.Items.Add(new TimesheetPeriod { Year = Year, Month = Month, LockAt = DateTime.UtcNow.AddMinutes(-1) });

        await Assert.ThrowsAsync<ArgumentException>(() => Approve(id, Director));
        await Assert.ThrowsAsync<ArgumentException>(() => Request(KiEnums.C));
        Assert.Null(KpiInForce());
    }

    [Fact]
    public async Task TheReasonForTheChangeIsTheKpisOwnReason()
    {
        var id = await Request(KiEnums.A, note: "Học sinh tiến bộ, phụ huynh khen");

        Assert.Equal(("Học sinh tiến bộ, phụ huynh khen", "Học sinh tiến bộ, phụ huynh khen"), (RequestOf(id).Note, RequestOf(id).Reason));
        await Approve(id, Director);
        Assert.Equal("Học sinh tiến bộ, phụ huynh khen", KpiInForce()?.Note);
    }

    [Fact]
    public async Task AClassWhoseTeacherIsFinalizedKeepsItsKpi()
    {
        var id = await Request(KiEnums.A);
        _uow.TimesheetSubmissions.As().Items.Add(new TimesheetSubmission { TeacherId = Teacher, Year = Year, Month = Month, Status = TimesheetSubmissionStatus.Finalized });

        var error = await Assert.ThrowsAsync<ArgumentException>(() => Approve(id, Director));
        Assert.Contains("đã chốt công", error.Message);
        await Assert.ThrowsAsync<ArgumentException>(() => Request(KiEnums.C));
        Assert.True(KpiChangeRules.IsLocked(await Locks(), _class.Id, _class.TeacherId));
    }

    [Fact]
    public async Task AClassTaughtByAClosedSubstituteIsLockedToo()
    {
        var substitute = Guid.NewGuid();
        var session = new TimeSheet { Date = new DateTime(Year, Month, 5), CompletedAt = DateTime.UtcNow };
        _uow.TimeSheets.As().Items.Add(session);
        _uow.ClassRoomTimeSheets.As().Items.Add(new ClassRoomTimeSheet { ClassRoomId = _class.Id, TimeSheetId = session.Id, TeacherId = substitute, NumberOfStudent = 1 });
        _uow.PayrollPayments.As().Items.Add(new PayrollPayment { TeacherId = substitute, Year = Year, Month = Month });

        var locks = await Locks();

        Assert.Equal(new[] { _class.Id }, locks.LockedClassroomIds);
        await Assert.ThrowsAsync<ArgumentException>(() => Request(KiEnums.A));
    }

    [Fact]
    public async Task ATeachersFilterFindsTheClassesTheyStoodInFor()
    {
        // The whole month was taught by a substitute, and the sessions are not confirmed yet.
        var substitute = Guid.NewGuid();
        foreach (var day in new[] { 3, 10, 17 })
        {
            var session = new TimeSheet { Date = new DateTime(Year, Month, day) };
            _uow.TimeSheets.As().Items.Add(session);
            _uow.ClassRoomTimeSheets.As().Items.Add(new ClassRoomTimeSheet { ClassRoomId = _class.Id, TimeSheetId = session.Id, TeacherId = substitute, NumberOfStudent = 1 });
        }

        var info = await Locks();

        Assert.Equal(new[] { substitute }, info.TeachersByClassroom[_class.Id]);
    }

    [Fact]
    public async Task AnOpenMonthIsNotLocked()
    {
        var locks = await Locks();
        Assert.False(locks.MonthLocked || KpiChangeRules.IsLocked(locks, _class.Id, _class.TeacherId));
    }

    private Task<Modules.Payroll.Contracts.KpiMonthInfoDTO> Locks() => KpiChangeRules.GetMonthInfoAsync(Year, Month, Sessions, _uow, default);

    [Fact]
    public async Task ARequestThatChangesNothingIsRefused()
    {
        _uow.TeacherClassMonthlyKPIs.As().Items.Add(new TeacherClassMonthlyKPI { ClassroomId = _class.Id, Year = Year, Month = Month, KPI = KiEnums.A, Note = "Lớp tiến bộ rõ" });

        await Assert.ThrowsAsync<ArgumentException>(() => Request(KiEnums.A));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AReasonIsRequired(string note)
    {
        var result = new RequestKpiChangeCommandValidator().Validate(new RequestKpiChangeCommand
        {
            ClassroomId = Guid.NewGuid(), Year = Year, Month = Month, KPI = KiEnums.A, Note = note,
        });
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Vui lòng nhập lý do đạt KPI.");
    }

    [Fact]
    public void ARejectionNeedsAReason()
    {
        Assert.False(new RejectKpiChangeCommandValidator().Validate(new RejectKpiChangeCommand { Id = Guid.NewGuid(), Note = " " }).IsValid);
    }

    /// <summary>The caller of the next handler, chosen per call.</summary>
    private sealed class SwitchableUser
    {
        public ICurrentUserService As(Guid id) => new Fixed(new CurrentUser(id, id == Manager ? "manager" : "director", "tenant", "x@x"));

        private sealed class Fixed(CurrentUser user) : ICurrentUserService
        {
            public Task<CurrentUser> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult(user);
        }
    }

    // ---- unit scope (HR extension, Phase 1)

    private Task<Guid> RequestIn(UnitScope scope) =>
        new RequestKpiChangeCommandHandler(_uow, new ClassroomQueries(_uow), Sessions, _user.As(Manager), _directory, _notifications, new ClassUnitScope(new ClassroomQueries(_uow)), Log(Manager))
            .Handle(new RequestKpiChangeCommand { Scope = scope, ClassroomId = _class.Id, Year = Year, Month = Month, KPI = KiEnums.A, Note = "Lớp tiến bộ rõ" }, default);

    [Fact]
    public async Task AClassOfAnotherUnitCannotBeRequested()
    {
        _class.OrgUnitId = Guid.NewGuid();

        await Assert.ThrowsAsync<OperationNotAllowedException>(() => RequestIn(UnitScope.Of(new[] { Guid.NewGuid() })));
        await Assert.ThrowsAsync<OperationNotAllowedException>(() => RequestIn(UnitScope.None));
        Assert.Empty(_uow.KpiChangeRequests.As().Items);
    }

    [Fact]
    public async Task AClassOfTheCallersUnitCanBeRequested()
    {
        _class.OrgUnitId = Guid.NewGuid();

        var id = await RequestIn(UnitScope.Of(new[] { _class.OrgUnitId!.Value }));

        Assert.Equal(KpiChangeRequestStatus.Pending, RequestOf(id).Status);
    }

    [Fact]
    public async Task ARequestOfAClassOutsideTheCallersUnitsCannotBeApprovedOrRejected()
    {
        _class.OrgUnitId = Guid.NewGuid();
        var id = await RequestIn(UnitScope.All);
        var other = UnitScope.Of(new[] { Guid.NewGuid() });
        var scope = new ClassUnitScope(new ClassroomQueries(_uow));

        await Assert.ThrowsAsync<OperationNotAllowedException>(() =>
            new ApproveKpiChangeCommandHandler(_uow, new ClassroomQueries(_uow), Sessions, _user.As(Director), _directory, _notifications, scope, Log(Director))
                .Handle(new ApproveKpiChangeCommand { Scope = other, Id = id }, default));
        await Assert.ThrowsAsync<OperationNotAllowedException>(() =>
            new RejectKpiChangeCommandHandler(_uow, new ClassroomQueries(_uow), _user.As(Director), _directory, _notifications, scope, Log(Director))
                .Handle(new RejectKpiChangeCommand { Scope = other, Id = id, Note = "Không đủ căn cứ" }, default));
        Assert.Equal(KpiChangeRequestStatus.Pending, RequestOf(id).Status);
    }
}
