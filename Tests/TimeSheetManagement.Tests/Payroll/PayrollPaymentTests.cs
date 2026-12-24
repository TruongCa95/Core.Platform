using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Domain.Entities.Payroll;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Modules.Payroll.Application.Commands.ApprovePayroll;
using Modules.Payroll.Application.Commands.MarkPayrollPaid;
using Modules.Payroll.Application.Commands.RevokePayrollApproval;
using Modules.Payroll.Application.Commands.UndoPayrollPaid;
using Modules.Payroll.Application.Commands.UpsertRevenueEntry;
using Modules.Payroll.Application.Queries.GetPayrollReport;
using Modules.Payroll.Application.Queries.GetRevenueReport;
using Modules.Classroom.Application.Services;
using Modules.Payroll.Application.Services;
using Modules.Timesheet.Application.Services;
using Modules.Payroll.Application.Validators;
using Modules.Payroll.Contracts;
using Xunit;

namespace TimeSheetManagement.Tests.Payroll;

public class PayrollPaymentTests
{
    private const int Year = 2026, Month = 11;
    private readonly PayrollUnitOfWork _uow = new();
    private readonly FakeDirectory _directory = new();
    private readonly FakeNotifications _notifications = new();
    private readonly FakeCurrentUser _currentUser = new();

    private PayrollAuditLog Log() => new(new Modules.Audit.Application.Services.AuditTrail(_uow, _currentUser, new Modules.Audit.Application.Services.AuditNoticeQueue()));
    private readonly MonthlyPayrollCalculator _calculator;
    private PayrollTimesheetSource Sessions => new(_uow, new ClassroomQueries(_uow));
    private readonly Guid _t1 = Guid.NewGuid(), _t2 = Guid.NewGuid();
    private readonly ClassRoom _classA, _classB;
    private readonly Salary _twoStudents;

    // T1 teaches A twice (2 students, KPI A = 1.25, allowance 20,000 a session):
    //   2 × 150,000 × 1.25 + 2 × 20,000 = 415,000 gross; 2% tax 8,300; net 406,700.
    // T2 teaches B once (1 student) and stands in once in A (1 student):
    //   100,000 + (100,000 × 1.25 + 20,000) = 245,000 gross; tax 4,900; net 240,100.
    public PayrollPaymentTests()
    {
        _calculator = new MonthlyPayrollCalculator(new PayrollRates(_uow, new CalculationSalaryService(_uow)), new TaxService(_uow), Sessions);
        _directory.Users[_t1] = new DirectoryUser(_t1, "t1", "t1@x", "Giáo viên Một");
        _directory.Users[_t2] = new DirectoryUser(_t2, "t2", "t2@x", "Giáo viên Hai");

        var defaultType = new TaxContractType { Code = "DEFAULT", Name = "Mặc định", IsDefault = true };
        _uow.Types.Items.Add(defaultType);
        _uow.Rules.Items.Add(new TaxRule { ContractTypeId = defaultType.Id, EffectiveYear = 2000, EffectiveMonth = 1, Method = TaxMethod.Flat, Rate = 0.02m });

        _twoStudents = new Salary { Level = LevelEnums.PrimarySchool, NumberOfStudent = 2, Money = 150_000 };
        _uow.Salaries.As().Items.AddRange(new[] { new Salary { Level = LevelEnums.PrimarySchool, NumberOfStudent = 1, Money = 100_000 }, _twoStudents });

        _classA = new ClassRoom { ClassCode = "A", ClassName = "Lớp A", Level = LevelEnums.PrimarySchool, Allowance = 20_000, TeacherId = _t1 };
        _classB = new ClassRoom { ClassCode = "B", ClassName = "Lớp B", Level = LevelEnums.PrimarySchool, TeacherId = _t2 };
        _uow.Classrooms.As().Items.AddRange(new[] { _classA, _classB });
        _uow.TeacherClassMonthlyKPIs.As().Items.Add(new TeacherClassMonthlyKPI { ClassroomId = _classA.Id, Year = Year, Month = Month, KPI = KiEnums.A });

        Session(_classA, 3, 2);
        Session(_classA, 10, 2);
        Session(_classB, 5, 1);
        Session(_classA, 17, 1, substitute: _t2);
        Session(_classA, 2, 2, month: 12);   // another month: not part of November

        _uow.TimesheetSubmissions.As().Items.Add(new TimesheetSubmission { TeacherId = _t1, Year = Year, Month = Month, Status = TimesheetSubmissionStatus.Finalized });
        _uow.TimesheetSubmissions.As().Items.Add(new TimesheetSubmission { TeacherId = _t2, Year = Year, Month = Month, Status = TimesheetSubmissionStatus.Submitted });
    }

    private void Session(ClassRoom cls, int day, int students, Guid? substitute = null, int month = Month, bool confirmed = true)
    {
        var ts = new TimeSheet { Date = new DateTime(Year, month, day), CompletedAt = confirmed ? DateTime.UtcNow : null };
        _uow.TimeSheets.As().Items.Add(ts);
        _uow.ClassRoomTimeSheets.As().Items.Add(new ClassRoomTimeSheet { ClassRoomId = cls.Id, TimeSheetId = ts.Id, NumberOfStudent = students, TeacherId = substitute });
    }

    private Task<PayrollActionResultDTO> Approve(params Guid[] teachers) => ApproveWith(teachers, Array.Empty<PayrollAdjustmentInput>());

    private Task<PayrollActionResultDTO> ApproveWith(Guid[] teachers, params PayrollAdjustmentInput[] adjustments) =>
        new ApprovePayrollCommandHandler(_uow, _calculator, _currentUser, _directory, _notifications, Sessions, new TaxService(_uow), Log())
            .Handle(new ApprovePayrollCommand { Year = Year, Month = Month, TeacherIds = teachers.ToList(), Adjustments = adjustments.ToList() }, default);

    private Task<PayrollActionResultDTO> MarkPaid(params Guid[] teachers) => MarkPaidWith(teachers, Array.Empty<PayrollAdjustmentInput>());

    private Task<PayrollActionResultDTO> MarkPaidWith(Guid[] teachers, params PayrollAdjustmentInput[] adjustments) =>
        new MarkPayrollPaidCommandHandler(_uow, _currentUser, _directory, _notifications, new TaxService(_uow), Log())
            .Handle(new MarkPayrollPaidCommand
            {
                Year = Year, Month = Month, TeacherIds = teachers.ToList(), PaidOn = new DateTime(2026, 12, 5), Adjustments = adjustments.ToList(),
            }, default);

    private static PayrollAdjustmentInput Adjust(Guid teacher, PayrollAdjustmentKind kind, decimal amount, PayrollAdjustmentTarget target, string reason = "Lý do") =>
        new() { TeacherId = teacher, Kind = kind, Amount = amount, Target = target, Reason = reason };

    private Task<PayrollReportDTO> Report() =>
        new GetPayrollReportQueryHandler(_uow, _calculator, _directory, _currentUser, Sessions).Handle(new GetPayrollReportQuery { Year = Year, Month = Month }, default);

    private PayrollPayment PaymentOf(Guid teacher) => _uow.PayrollPayments.As().Items.Single(p => p.TeacherId == teacher);

    [Fact]
    public async Task PayIsComputedLikeTheTimesheetPage()
    {
        var pay = (await _calculator.ComputeAsync(Year, Month)).ToDictionary(p => p.TeacherId);

        Assert.Equal((415_000m, 8_300m, 406_700m, 2), (pay[_t1].Gross, pay[_t1].Tax, pay[_t1].Net, pay[_t1].Sessions));
        Assert.Equal((245_000m, 4_900m, 240_100m), (pay[_t2].Gross, pay[_t2].Tax, pay[_t2].Net));
        var standIn = pay[_t2].Lines.Single(l => l.ClassroomId == _classA.Id);
        Assert.Equal((1, 100_000m, 1.25m, 20_000m, 145_000m), (standIn.Sessions, standIn.BaseSalary, standIn.KpiFactor, standIn.Allowance, standIn.Gross));
    }

    [Fact]
    public async Task UnconfirmedSessionsAreNotPaid()
    {
        // A day that passed without "đã dạy xong" is "chưa xác nhận": listed, but not paid until the teacher confirms it.
        Session(_classA, 24, 2, confirmed: false);

        var pay = (await _calculator.ComputeAsync(Year, Month)).ToDictionary(p => p.TeacherId);

        Assert.Equal((415_000m, 2), (pay[_t1].Gross, pay[_t1].Sessions));
    }

    [Fact]
    public async Task SubmittedAndFinalizedMonthsAreApproved()
    {
        // _t1 is finalized; _t2 has only submitted (the closing date may not have come yet): both can be approved.
        var result = await Approve(_t1, _t2);

        Assert.Equal(2, result.Done);
        Assert.Empty(result.Skipped);
        Assert.Equal(PayrollPaymentStatus.Approved, PaymentOf(_t2).Status);
    }

    [Fact]
    public async Task EveryStepOfAPaymentIsLoggedOnceWithItsAmountsAndNoUnit()
    {
        await Approve(_t1);
        await MarkPaid(_t1);
        await new UndoPayrollPaidCommandHandler(_uow, _currentUser, _directory, Log()).Handle(new UndoPayrollPaidCommand { Year = Year, Month = Month, TeacherId = _t1 }, default);
        await new RevokePayrollApprovalCommandHandler(_uow, _directory, _currentUser, Log()).Handle(new RevokePayrollApprovalCommand { Year = Year, Month = Month, TeacherId = _t1 }, default);

        var lines = _uow.AuditEntries.As().Items.OrderBy(e => e.OccurredAtUtc).ToList();
        Assert.Equal(new[] { PayrollAuditActions.PaymentApproved, PayrollAuditActions.PaymentPaid, PayrollAuditActions.PaymentPaidUndone, PayrollAuditActions.PaymentRevoked },
            lines.Select(l => l.Action));
        Assert.All(lines, l => { Assert.Equal("PAYROLL", l.Module); Assert.Null(l.OrgUnitId); });
        Assert.Contains("415.000", lines[0].After);   // the approved gross
        Assert.Null(lines[3].After);                   // a withdrawn approval has no state afterwards
        Assert.NotNull(lines[3].Before);
    }

    [Fact]
    public async Task MonthsNotHandedInAreNotApproved()
    {
        // Reopened for changes: the teacher can edit again, so the pay is not settled.
        _uow.TimesheetSubmissions.As().Items.Single(s => s.TeacherId == _t2).Status = TimesheetSubmissionStatus.Reopened;

        var result = await Approve(_t1, _t2);
        var skipped = Assert.Single(result.Skipped);

        Assert.Equal(1, result.Done);
        Assert.Equal((_t2, "Giáo viên chưa submit bảng công tháng này."), (skipped.TeacherId, skipped.Reason));
        Assert.False((await Report()).Rows.Single(r => r.TeacherId == _t2).CanApprove);
    }

    [Fact]
    public async Task ApprovedAmountsAreFrozen()
    {
        _uow.TimesheetSubmissions.As().Items.Single(s => s.TeacherId == _t2).Status = TimesheetSubmissionStatus.Reopened;
        var result = await Approve(_t1, _t2);

        Assert.Equal(1, result.Done);
        Assert.Equal((PayrollPaymentStatus.Approved, 406_700m), (PaymentOf(_t1).Status, PaymentOf(_t1).Net));

        // A rate changed after approval does not change what was approved; the report shows the drift.
        _twoStudents.Money = 200_000;
        var row = (await Report()).Rows.Single(r => r.TeacherId == _t1);
        Assert.Equal(406_700m, row.Net);
        Assert.NotNull(row.LiveNet);
        Assert.False(row.CanApprove);
        Assert.True((await Report()).Rows.Single(r => r.TeacherId == _t2).Payment == null);
    }

    [Fact]
    public async Task ApprovedPayIsPaidOnceAndTheTeacherIsTold()
    {
        await Approve(_t1);
        var paid = await MarkPaid(_t1, _t2);

        Assert.Equal(1, paid.Done);
        Assert.Equal("Chưa được duyệt thanh toán.", Assert.Single(paid.Skipped).Reason);
        Assert.Equal((PayrollPaymentStatus.Paid, new DateTime(2026, 12, 5)), (PaymentOf(_t1).Status, PaymentOf(_t1).PaidOn));
        Assert.Contains(_notifications.Sent, n => n.Type == "PAYROLL_PAID" && n.Recipients.Contains(_t1));
        Assert.Single((await MarkPaid(_t1)).Skipped);
    }

    [Fact]
    public async Task PaidPayMustBeUndoneBeforeTheApprovalIsWithdrawn()
    {
        await Approve(_t1);
        await MarkPaid(_t1);
        var revoke = new RevokePayrollApprovalCommand { Year = Year, Month = Month, TeacherId = _t1 };

        await Assert.ThrowsAsync<ArgumentException>(() => new RevokePayrollApprovalCommandHandler(_uow, _directory, _currentUser, Log()).Handle(revoke, default));

        Assert.True(await new UndoPayrollPaidCommandHandler(_uow, _currentUser, _directory, Log()).Handle(new UndoPayrollPaidCommand { Year = Year, Month = Month, TeacherId = _t1 }, default));
        Assert.Equal(PayrollPaymentStatus.Approved, PaymentOf(_t1).Status);
        Assert.True(await new RevokePayrollApprovalCommandHandler(_uow, _directory, _currentUser, Log()).Handle(revoke, default));
        Assert.Empty(_uow.PayrollPayments.As().Items);
    }

    [Fact]
    public async Task RevenueIsSetAgainstApprovedAndPendingPayroll()
    {
        var upsert = new UpsertRevenueEntryCommandHandler(_uow, _currentUser, new ClassroomQueries(_uow));
        await upsert.Handle(new UpsertRevenueEntryCommand { Year = Year, Month = Month, ClassroomId = _classA.Id, Amount = 1_000_000 }, default);
        await upsert.Handle(new UpsertRevenueEntryCommand { Year = Year, Month = Month, Amount = 200_000, Note = "Bán tài liệu" }, default);
        await Approve(_t1);

        var report = await new GetRevenueReportQueryHandler(_uow, _calculator, new ClassroomQueries(_uow)).Handle(new GetRevenueReportQuery { Year = Year }, default);
        var november = report.Months.Single(m => m.Month == Month);

        Assert.Equal((1_200_000m, 415_000m, 245_000m, 540_000m), (november.Revenue, november.PayrollApproved, november.PayrollPending, november.Profit));
        var classA = november.Classes.Single(c => c.ClassroomId == _classA.Id);
        Assert.Equal((1_000_000m, 560_000m), (classA.Revenue, classA.PayrollCost));
        Assert.Equal(200_000m, november.Classes.Single(c => c.ClassroomId == null).Revenue);
        Assert.Equal(12, report.Months.Count);
    }

    [Fact]
    public async Task ABonusIntoNetIsAddedAfterTax()
    {
        await ApproveWith(new[] { _t1 }, Adjust(_t1, PayrollAdjustmentKind.Bonus, 500_000, PayrollAdjustmentTarget.Net, "Thưởng nóng"));

        // 415,000 gross and 8,300 tax stay; the bonus goes straight into the take-home pay.
        Assert.Equal((415_000m, 8_300m, 906_700m), (PaymentOf(_t1).Gross, PaymentOf(_t1).Tax, PaymentOf(_t1).Net));
        var row = (await Report()).Rows.Single(r => r.TeacherId == _t1);
        Assert.Equal(906_700m, row.Net);
        // The bonus is not a timesheet change: no "live figure differs" warning.
        Assert.Null(row.LiveNet);
        var adjustment = Assert.Single(row.Payment!.Adjustments);
        Assert.Equal((PayrollAdjustmentStage.Approval, 500_000m, "Thưởng nóng"), (adjustment.Stage, adjustment.SignedAmount, adjustment.Reason));
    }

    [Fact]
    public async Task APenaltyIntoGrossIsTaxedAgain()
    {
        await ApproveWith(new[] { _t1 }, Adjust(_t1, PayrollAdjustmentKind.Penalty, 15_000, PayrollAdjustmentTarget.Gross));

        // 415,000 − 15,000 = 400,000 gross; 2% tax on it = 8,000; net 392,000.
        Assert.Equal((400_000m, 8_000m, 392_000m), (PaymentOf(_t1).Gross, PaymentOf(_t1).Tax, PaymentOf(_t1).Net));
        Assert.Equal((415_000m, 8_300m), (PaymentOf(_t1).BaseGross, PaymentOf(_t1).BaseTax));
    }

    [Fact]
    public async Task AdjustmentsThatLeaveNothingToPayAreRefused()
    {
        var result = await ApproveWith(new[] { _t1 }, Adjust(_t1, PayrollAdjustmentKind.Penalty, 1_000_000, PayrollAdjustmentTarget.Net));

        Assert.Equal((0, "Thực nhận sau điều chỉnh không được âm."), (result.Done, Assert.Single(result.Skipped).Reason));
        Assert.Empty(_uow.PayrollAdjustments.As().Items);
    }

    [Fact]
    public async Task ACorrectionWhenPayingChangesWhatIsPaidNotWhatWasApproved()
    {
        await ApproveWith(new[] { _t1 }, Adjust(_t1, PayrollAdjustmentKind.Bonus, 100_000, PayrollAdjustmentTarget.Net));
        // Last month was underpaid by 50,000 (taxed, into gross); and 20,000 was paid twice (into net).
        await MarkPaidWith(new[] { _t1 },
            Adjust(_t1, PayrollAdjustmentKind.AddBack, 50_000, PayrollAdjustmentTarget.Gross, "Bù tháng 10"),
            Adjust(_t1, PayrollAdjustmentKind.Deduction, 20_000, PayrollAdjustmentTarget.Net, "Trừ khoản trả trùng"));

        var payment = PaymentOf(_t1);
        // Approved: 415,000 − 8,300 + 100,000 = 506,700. Paid: gross 465,000, tax 9,300, + 100,000 − 20,000 = 535,700.
        Assert.Equal((415_000m, 506_700m), (payment.Gross, payment.Net));
        Assert.Equal((465_000m, 9_300m, 535_700m), (payment.PaidGross, payment.PaidTax, payment.PaidNet));
        Assert.Equal(535_700m, (await Report()).Rows.Single(r => r.TeacherId == _t1).Net);

        // Undoing "paid" drops the corrections and keeps the approval's bonus.
        await new UndoPayrollPaidCommandHandler(_uow, _currentUser, _directory, Log()).Handle(new UndoPayrollPaidCommand { Year = Year, Month = Month, TeacherId = _t1 }, default);
        Assert.Null(PaymentOf(_t1).PaidNet);
        Assert.Equal(PayrollAdjustmentStage.Approval, Assert.Single(_uow.PayrollAdjustments.As().Items).Stage);
    }

    [Fact]
    public async Task WithdrawingTheApprovalRemovesItsAdjustments()
    {
        await ApproveWith(new[] { _t1 }, Adjust(_t1, PayrollAdjustmentKind.Bonus, 100_000, PayrollAdjustmentTarget.Net));

        await new RevokePayrollApprovalCommandHandler(_uow, _directory, _currentUser, Log()).Handle(new RevokePayrollApprovalCommand { Year = Year, Month = Month, TeacherId = _t1 }, default);

        Assert.Empty(_uow.PayrollAdjustments.As().Items);
    }

    [Fact]
    public async Task AdjustmentsAreACostOfTheMonthWithoutAClass()
    {
        await ApproveWith(new[] { _t1 }, Adjust(_t1, PayrollAdjustmentKind.Bonus, 100_000, PayrollAdjustmentTarget.Net));

        var report = await new GetRevenueReportQueryHandler(_uow, _calculator, new ClassroomQueries(_uow)).Handle(new GetRevenueReportQuery { Year = Year }, default);
        var november = report.Months.Single(m => m.Month == Month);

        Assert.Equal(515_000m, november.PayrollApproved);
        Assert.Equal(100_000m, november.Classes.Single(c => c.ClassroomId == null).PayrollCost);
    }

    [Theory]
    [InlineData(0, "Lý do", "Số tiền điều chỉnh phải lớn hơn 0.")]
    [InlineData(10_000, " ", "Vui lòng nhập lý do của khoản điều chỉnh.")]
    public void AnAdjustmentNeedsAnAmountAndAReason(decimal amount, string reason, string error)
    {
        var result = new ApprovePayrollCommandValidator().Validate(new ApprovePayrollCommand
        {
            Year = Year, Month = Month, TeacherIds = new() { _t1 },
            Adjustments = new() { Adjust(_t1, PayrollAdjustmentKind.Bonus, amount, PayrollAdjustmentTarget.Net, reason) },
        });
        Assert.Contains(result.Errors, e => e.ErrorMessage == error);
    }

    [Fact]
    public void AnAdjustmentMustBeForAChosenTeacher()
    {
        var result = new MarkPayrollPaidCommandValidator().Validate(new MarkPayrollPaidCommand
        {
            Year = Year, Month = Month, TeacherIds = new() { _t1 },
            Adjustments = new() { Adjust(_t2, PayrollAdjustmentKind.AddBack, 10_000, PayrollAdjustmentTarget.Net) },
        });
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Khoản điều chỉnh phải thuộc một giáo viên đang được chọn.");
    }

    [Fact]
    public void ARevenueFigureMustNotBeZero()
    {
        var result = new UpsertRevenueEntryCommandValidator().Validate(new UpsertRevenueEntryCommand { Year = Year, Month = Month, Amount = 0 });
        Assert.Equal("Số tiền phải khác 0.", Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public void ApprovingOrPayingNeedsTeachersAndARealMonth()
    {
        Assert.False(new ApprovePayrollCommandValidator().Validate(new ApprovePayrollCommand { Year = Year, Month = Month }).IsValid);
        Assert.False(new ApprovePayrollCommandValidator().Validate(new ApprovePayrollCommand { Year = Year, Month = 0, TeacherIds = { _t1 } }).IsValid);
        Assert.False(new MarkPayrollPaidCommandValidator().Validate(new MarkPayrollPaidCommand
        {
            Year = Year, Month = Month, TeacherIds = { _t1 }, PaidOn = DateTime.Today.AddDays(10),
        }).IsValid);
        Assert.True(new MarkPayrollPaidCommandValidator().Validate(new MarkPayrollPaidCommand { Year = Year, Month = Month, TeacherIds = { _t1 } }).IsValid);
    }

    // ---- Fakes ----------------------------------------------------------------------------------------------

    internal sealed class FakeCurrentUser : ICurrentUserService
    {
        public Task<CurrentUser> GetAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new CurrentUser(Guid.NewGuid(), "director", "tenant", "director@x"));
    }

    internal sealed class FakeDirectory : IUserDirectory
    {
        public readonly Dictionary<Guid, DirectoryUser> Users = new();
        public Task<DirectoryUser?> FindByIdAsync(string tenantId, Guid id, CancellationToken cancellationToken = default) => Task.FromResult(Users.GetValueOrDefault(id));
        public Task<IReadOnlyList<DirectoryUser>> GetAllAsync(string tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DirectoryUser>>(Users.Values.ToList());
        public Task<IReadOnlyList<DirectoryUser>> GetByIdsAsync(string tenantId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DirectoryUser>>(Users.Values.Where(u => ids.Contains(u.Id)).ToList());
        public Task<IReadOnlyList<DirectoryRole>> GetRolesAsync(string tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DirectoryRole>>(Array.Empty<DirectoryRole>());
        public Task<IReadOnlyList<DirectoryUser>> GetByPermissionAsync(string tenantId, string permission, bool includeAdministrators, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DirectoryUser>>(Array.Empty<DirectoryUser>());
        public Task<IReadOnlyList<DirectoryUser>> GetByRolesAsync(string tenantId, IReadOnlyCollection<string> roleCodes, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DirectoryUser>>(Array.Empty<DirectoryUser>());
    }

    internal sealed class FakeNotifications : INotificationService
    {
        public readonly List<(string Type, List<Guid> Recipients)> Sent = new();
        public Task NotifyAsync(IEnumerable<DirectoryUser> recipients, NotificationMessage message, CancellationToken cancellationToken = default)
        {
            Sent.Add((message.Type, recipients.Select(r => r.Id).ToList()));
            return Task.CompletedTask;
        }
    }
}

internal static class RepositoryTestExtensions
{
    /// <summary>The list behind a repository of the test unit of work.</summary>
    public static ListRepository<T> As<T>(this Domain.Repositories.IRepository<T> repository) where T : Domain.Entities.BaseEntity =>
        (ListRepository<T>)repository;
}
