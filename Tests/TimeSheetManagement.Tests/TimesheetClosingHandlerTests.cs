using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using Domain.Entities.Payroll;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Modules.Timesheet.Application.Commands.ReopenTimesheetMonth;
using Modules.Timesheet.Application.Commands.SubmitTimesheetMonth;
using Modules.Timesheet.Application.Queries.GetMonthClosingStatus;
using Modules.Timesheet.Application.Validators;
using Modules.Payroll.Application.Services;
using TimeSheetManagement.Tests.Payroll;
using Xunit;

namespace TimeSheetManagement.Tests
{
    public class TimesheetClosingHandlerTests
    {
        private const int Year = 2026, Month = 11;
        private static readonly Guid Teacher = Guid.NewGuid();
        private readonly PayrollUnitOfWork _uow = new();
        private readonly TeacherUser _user = new();
        private readonly PayrollPaymentTests.FakeDirectory _directory = new();
        private readonly PayrollPaymentTests.FakeNotifications _notifications = new();
        private readonly Grants _grants = new("TIMESHEET.SUBMIT");

        private Task<bool> Submit() =>
            new SubmitTimesheetMonthCommandHandler(_uow, _user, _directory, _notifications).Handle(new SubmitTimesheetMonthCommand { Year = Year, Month = Month }, default);

        private void SetClosingDate(DateTime utc) => _uow.Periods.Items.Add(new TimesheetPeriod { Year = Year, Month = Month, LockAt = utc });

        [Fact]
        public async Task ATeacherCannotSubmitBeforeTheClosingDateIsSet()
        {
            var error = await Assert.ThrowsAsync<ArgumentException>(Submit);
            Assert.Contains("chưa đặt ngày chốt công", error.Message);
        }

        [Fact]
        public async Task OnceTheClosingDateIsSetTheTeacherSubmitsAndCanNoLongerEdit()
        {
            SetClosingDate(DateTime.UtcNow.AddDays(5));
            var before = await new GetMonthClosingStatusQueryHandler(_uow, _user, _grants).Handle(new GetMonthClosingStatusQuery { Year = Year, Month = Month }, default);
            Assert.True(before.CanSubmit);
            Assert.True(before.CanEdit);

            Assert.True(await Submit());

            var after = await new GetMonthClosingStatusQueryHandler(_uow, _user, _grants).Handle(new GetMonthClosingStatusQuery { Year = Year, Month = Month }, default);
            Assert.Equal("Submitted", after.MyStatus);
            Assert.False(after.CanSubmit);
            Assert.False(after.CanEdit);
            await Assert.ThrowsAsync<ArgumentException>(Submit);
        }

        [Fact]
        public async Task AMonthWhosePayIsApprovedCannotBeReopened()
        {
            _uow.PayrollPayments.As().Items.Add(new PayrollPayment { TeacherId = Teacher, Year = Year, Month = Month, Status = PayrollPaymentStatus.Approved });
            var handler = new ReopenTimesheetMonthCommandHandler(_uow, _user, _directory, _notifications, new Grants("TIMESHEET.REOPEN"),
                new PayrollRates(_uow, new CalculationSalaryService(_uow)));

            var error = await Assert.ThrowsAsync<ArgumentException>(() =>
                handler.Handle(new ReopenTimesheetMonthCommand { TeacherId = Teacher, Year = Year, Month = Month }, default));
            Assert.Contains("hủy duyệt", error.Message);
        }

        [Fact]
        public void AnImpossibleMonthIsRejected()
        {
            var result = new SubmitTimesheetMonthCommandValidator().Validate(new SubmitTimesheetMonthCommand { Year = Year, Month = 13 });
            Assert.False(result.IsValid);
            Assert.Equal("Tháng hoặc năm không hợp lệ.", Assert.Single(result.Errors).ErrorMessage);
        }

        private sealed class TeacherUser : ICurrentUserService
        {
            public Task<CurrentUser> GetAsync(CancellationToken cancellationToken = default) =>
                Task.FromResult(new CurrentUser(Teacher, "teacher", "tenant", "t@x"));
        }

        private sealed class Grants(params string[] granted) : IPermissionService
        {
            public Task<bool> HasAsync(string permission, CancellationToken cancellationToken = default) => Task.FromResult(granted.Contains(permission));
            public Task EnsureAsync(string permission, string deniedMessage, CancellationToken cancellationToken = default) =>
                granted.Contains(permission) ? Task.CompletedTask : throw new UnauthorizedAccessException(deniedMessage);
            public Task<(IReadOnlyList<string> Permissions, long Version)> GetEffectiveAsync(CancellationToken cancellationToken = default) =>
                Task.FromResult<(IReadOnlyList<string>, long)>((granted, 1));
        }
    }
}
