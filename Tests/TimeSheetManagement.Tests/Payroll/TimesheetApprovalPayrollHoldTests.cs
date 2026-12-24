using BuildingBlocks.Identity;
using Domain.Entities.Payroll;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Modules.Approval.Contracts;
using Modules.Classroom.Application.Services;
using Modules.Payroll.Application.Commands.ApprovePayroll;
using Modules.Payroll.Application.Messages;
using Modules.Payroll.Application.Queries.GetPayrollReport;
using Modules.Payroll.Application.Services;
using Modules.Payroll.Contracts;
using Modules.Timesheet.Application.Services;
using Xunit;

namespace TimeSheetManagement.Tests.Payroll;

/// <summary>Main case of D8: a month held by the approval flow cannot be approved for pay, and the report says why.</summary>
public class TimesheetApprovalPayrollHoldTests
{
    private const int Year = 2026, Month = 11;
    private readonly PayrollUnitOfWork _uow = new();
    private readonly PayrollPaymentTests.FakeDirectory _directory = new();
    private readonly PayrollPaymentTests.FakeNotifications _notifications = new();
    private readonly PayrollPaymentTests.FakeCurrentUser _user = new();
    private readonly Guid _held = Guid.NewGuid(), _free = Guid.NewGuid();
    private readonly PayrollTimesheetSource _source;
    private readonly MonthlyPayrollCalculator _calculator;

    public TimesheetApprovalPayrollHoldTests()
    {
        _source = new PayrollTimesheetSource(_uow, new ClassroomQueries(_uow), new FakeApprovalRequests { Held = _held });
        _calculator = new MonthlyPayrollCalculator(new PayrollRates(_uow, new CalculationSalaryService(_uow)), new TaxService(_uow), _source);
        var type = new TaxContractType { Code = "DEFAULT", Name = "Mặc định", IsDefault = true };
        _uow.Types.Items.Add(type);
        _uow.Rules.Items.Add(new TaxRule { ContractTypeId = type.Id, EffectiveYear = 2000, EffectiveMonth = 1, Method = TaxMethod.Flat, Rate = 0.02m });
        _uow.Salaries.As().Items.Add(new Salary { Level = LevelEnums.PrimarySchool, NumberOfStudent = 1, Money = 100_000 });
        foreach (var teacher in new[] { _held, _free })
        {
            _directory.Users[teacher] = new DirectoryUser(teacher, "t", "t@x", "GV");
            var cls = new ClassRoom { ClassCode = teacher.ToString("N")[..4], ClassName = "L", Level = LevelEnums.PrimarySchool, TeacherId = teacher };
            _uow.Classrooms.As().Items.Add(cls);
            var ts = new TimeSheet { Date = new DateTime(Year, Month, 3), CompletedAt = DateTime.UtcNow };
            _uow.TimeSheets.As().Items.Add(ts);
            _uow.ClassRoomTimeSheets.As().Items.Add(new ClassRoomTimeSheet { ClassRoomId = cls.Id, TimeSheetId = ts.Id, NumberOfStudent = 1 });
            // Both are finalized, so only the hold tells them apart.
            _uow.TimesheetSubmissions.As().Items.Add(new TimesheetSubmission { TeacherId = teacher, Year = Year, Month = Month, Status = TimesheetSubmissionStatus.Finalized });
        }
    }

    [Fact]
    public async Task AHeldMonthIsSkippedAndTheReportSaysWhy()
    {
        var report = await new GetPayrollReportQueryHandler(_uow, _calculator, _directory, _user, _source).Handle(new GetPayrollReportQuery { Year = Year, Month = Month }, default);
        var held = report.Rows.Single(r => r.TeacherId == _held);
        Assert.True(held.ApprovalHeld);
        Assert.False(held.CanApprove);
        Assert.Equal("Finalized", held.ClosingStatus);
        Assert.True(report.Rows.Single(r => r.TeacherId == _free).CanApprove);

        var result = await new ApprovePayrollCommandHandler(_uow, _calculator, _user, _directory, _notifications, _source, new TaxService(_uow),
                new PayrollAuditLog(new Modules.Audit.Application.Services.AuditTrail(_uow, _user, new Modules.Audit.Application.Services.AuditNoticeQueue())))
            .Handle(new ApprovePayrollCommand { Year = Year, Month = Month, TeacherIds = new List<Guid> { _held, _free } }, default);
        Assert.Equal(1, result.Done);
        Assert.Equal(PayrollMessages.ApprovalInProgress, Assert.Single(result.Skipped, s => s.TeacherId == _held).Reason);
    }
}
