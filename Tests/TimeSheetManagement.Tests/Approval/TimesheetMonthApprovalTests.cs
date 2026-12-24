using BuildingBlocks.Identity;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Modules.Audit.Application.Services;
using Modules.Timesheet.Application.Commands.FinalizeTimesheetMonth;
using Modules.Timesheet.Application.Services;
using TimeSheetManagement.Tests.Payroll;
using Xunit;

namespace TimeSheetManagement.Tests.Approval;

/// <summary>Main cases of the Timesheet side of the approval flow: legacy finalize unchanged, and refused while a request is active (D7).</summary>
public class TimesheetMonthApprovalTests
{
    private const int Year = 2026, Month = 11;
    private readonly Guid _teacher = Guid.NewGuid();
    private readonly PayrollUnitOfWork _uow = new();
    private readonly PayrollPaymentTests.FakeCurrentUser _user = new();
    private readonly PayrollPaymentTests.FakeDirectory _directory = new();
    private readonly PayrollPaymentTests.FakeNotifications _notifications = new();

    private FinalizeTimesheetMonthCommandHandler Handler(FakeApprovalRequests approvals)
    {
        var log = new TimesheetAuditLog(new AuditTrail(_uow, _user, new AuditNoticeQueue()));
        _directory.Users[_teacher] = new DirectoryUser(_teacher, "t", "t@x", "GV");
        return new FinalizeTimesheetMonthCommandHandler(_uow, _user, Perms(), approvals, new TimesheetMonthFinalizer(_uow, _directory, _notifications, log));
    }

    private static ApprovalHarness.FakePermissions Perms() { var p = new ApprovalHarness.FakePermissions(); p.Granted.Add("TIMESHEET.FINALIZE"); return p; }

    private Task<bool> Finalize(FakeApprovalRequests approvals) =>
        Handler(approvals).Handle(new FinalizeTimesheetMonthCommand { TeacherId = _teacher, Year = Year, Month = Month }, default);

    [Fact]
    public async Task FinalizeWithNoActiveRequestFinalizesAndLogsAsBefore()
    {
        await Finalize(new FakeApprovalRequests());

        Assert.Equal(TimesheetSubmissionStatus.Finalized, Assert.Single(_uow.TimesheetSubmissions.As().Items).Status);
        Assert.Equal(TimesheetAuditActions.Finalized, Assert.Single(_uow.AuditEntries.As().Items).Action);
    }

    [Fact]
    public async Task FinalizeIsRefusedWhileARequestIsActive()
    {
        await Assert.ThrowsAsync<System.Data.DuplicateNameException>(() => Finalize(new FakeApprovalRequests { HasActive = true }));
        Assert.Empty(_uow.TimesheetSubmissions.As().Items);
    }
}
