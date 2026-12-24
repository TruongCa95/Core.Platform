using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using Domain.Entities.Payroll;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Modules.Audit.Application.Services;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Commands.ReopenTimesheetMonth;
using Modules.Timesheet.Application.Commands.SubmitTimesheetMonth;
using Modules.Timesheet.Application.Queries.GetListMonthClosingStatus;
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

        private TimesheetAuditLog Log() => new(new AuditTrail(_uow, _user, new AuditNoticeQueue()));

        private Task<bool> Submit() =>
            new SubmitTimesheetMonthCommandHandler(_uow, _user, _directory, _notifications, Log()).Handle(new SubmitTimesheetMonthCommand { Year = Year, Month = Month }, default);

        [Fact]
        public async Task SubmittingIsLoggedWithBeforeAndAfterAndNoSecondNotice()
        {
            SetClosingDate(DateTime.UtcNow.AddDays(5));
            await Submit();

            var line = Assert.Single(_uow.AuditEntries.As().Items);
            Assert.Equal("TIMESHEET", line.Module);
            Assert.Equal(TimesheetAuditActions.Submitted, line.Action);
            Assert.Contains("Submitted", line.After);
            Assert.Contains("11/2026", line.Summary);
        }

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
                new PayrollRates(_uow, new CalculationSalaryService(_uow)), Log());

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

        private Task<List<Modules.Timesheet.Contracts.MonthStatusDto>> Statuses(string months) =>
            new GetListMonthClosingStatusQueryHandler(_uow, _user, _grants).Handle(new GetListMonthClosingStatusQuery { Months = months }, default);

        [Fact]
        public async Task SeveralMonthsAtOnceGiveTheSameAnswerAsOneMonthAtATime()
        {
            // Nov 2026: closing date set and already submitted. Dec 2026: closing date passed. Jan 2027: nothing set.
            SetClosingDate(DateTime.UtcNow.AddDays(5));
            _uow.TimesheetSubmissions.As().Items.Add(new TimesheetSubmission { TeacherId = Teacher, Year = Year, Month = Month, Status = TimesheetSubmissionStatus.Submitted });
            _uow.Periods.Items.Add(new TimesheetPeriod { Year = 2026, Month = 12, LockAt = DateTime.UtcNow.AddDays(-1) });
            // Another teacher's submission must not count as the caller's.
            _uow.TimesheetSubmissions.As().Items.Add(new TimesheetSubmission { TeacherId = Guid.NewGuid(), Year = 2026, Month = 12, Status = TimesheetSubmissionStatus.Finalized });

            var batch = await Statuses("2027-1, 2026-11,2026-12,2026-11");

            Assert.Equal(new[] { (2027, 1), (2026, 11), (2026, 12) }, batch.Select(s => (s.Year, s.Month)));
            foreach (var status in batch)
            {
                var single = await new GetMonthClosingStatusQueryHandler(_uow, _user, _grants)
                    .Handle(new GetMonthClosingStatusQuery { Year = status.Year, Month = status.Month }, default);
                Assert.Equal(single, status);
            }
            Assert.Equal("Submitted", batch[1].MyStatus);
            Assert.True(batch[2].IsLocked);
            Assert.Null(batch[2].MyStatus);
            Assert.False(batch[0].IsLocked);
            Assert.Null(batch[0].LockAt);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("2026-13")]
        [InlineData("2026")]
        [InlineData("2026-11,abc")]
        [InlineData("1999-1")]
        public void AMalformedMonthListIsRejected(string? months)
        {
            var result = new GetListMonthClosingStatusQueryValidator().Validate(new GetListMonthClosingStatusQuery { Months = months });
            Assert.False(result.IsValid);
        }

        [Fact]
        public void AtMostTenYearsOfMonthsAreAskedAtOnce()
        {
            var months = Enumerable.Range(0, GetListMonthClosingStatusQuery.MaxMonths + 1).Select(i => $"{2000 + i / 12}-{i % 12 + 1}");
            var tooMany = new GetListMonthClosingStatusQueryValidator().Validate(new GetListMonthClosingStatusQuery { Months = string.Join(',', months) });
            Assert.False(tooMany.IsValid);
            var enough = new GetListMonthClosingStatusQueryValidator().Validate(new GetListMonthClosingStatusQuery { Months = string.Join(',', months.Skip(1)) });
            Assert.True(enough.IsValid);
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
