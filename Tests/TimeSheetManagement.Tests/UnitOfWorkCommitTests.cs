using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Models;
using BuildingBlocks.Persistence;
using Domain.Entities.TimeSheet;
using Infrastructure.Database;
using Infrastructure.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace TimeSheetManagement.Tests
{
    /// <summary>The unit of work is the only place that saves, after its commit checks, and runs after-commit actions.</summary>
    public class UnitOfWorkCommitTests
    {
        private static readonly ITenantContext Tenant = new FixedTenant("tenant-a");

        private sealed class FixedTenant(string id) : ITenantContext
        {
            public string? TenantId { get; set; } = id;
        }

        private readonly DbContextOptions<MySqlDBContext> _options =
            new DbContextOptionsBuilder<MySqlDBContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

        private UnitOfWork NewUnitOfWork(MySqlDBContext context, params ICommitCheck[] checks) => new(
            context,
            new Repository<TimeSheet>(context), new Repository<ClassRoom>(context), new Repository<ClassRoomTimeSheet>(context),
            new Repository<Students>(context), new Repository<Salary>(context), new Repository<TimesheetReview>(context),
            new Repository<StudentClasses>(context), commitChecks: checks);

        private int SavedStudents()
        {
            using var fresh = new MySqlDBContext(_options, Tenant);
            return fresh.Set<Students>().Count();
        }

        [Fact]
        public async Task RepositoriesOnlyStageAndTheUnitOfWorkSavesEverythingAtOnce()
        {
            using var context = new MySqlDBContext(_options, Tenant);
            var uow = NewUnitOfWork(context);

            await uow.Students.AddAsync(new Students { Name = "A" });
            await uow.Students.AddRangeAsync(new[] { new Students { Name = "B" } });
            Assert.Equal(0, SavedStudents());

            await uow.CompleteAsync();
            Assert.Equal(2, SavedStudents());
        }

        [Fact]
        public async Task ARefusingCommitCheckSavesNothingAndSkipsAfterCommitActions()
        {
            using var context = new MySqlDBContext(_options, Tenant);
            var uow = NewUnitOfWork(context, new Refuse());
            var mailed = false;

            await uow.Students.AddAsync(new Students { Name = "A" });
            uow.AfterCommit(() => { mailed = true; return Task.CompletedTask; });

            await Assert.ThrowsAsync<OperationNotAllowedException>(() => uow.CompleteAsync());
            Assert.Equal(0, SavedStudents());
            Assert.False(mailed);
        }

        [Fact]
        public async Task AfterCommitActionsRunOnceTheSaveSucceeded()
        {
            using var context = new MySqlDBContext(_options, Tenant);
            var uow = NewUnitOfWork(context);
            var savedWhenRun = -1;

            await uow.Students.AddAsync(new Students { Name = "A" });
            uow.AfterCommit(() => { savedWhenRun = SavedStudents(); return Task.CompletedTask; });
            await uow.CompleteAsync();

            Assert.Equal(1, savedWhenRun);
        }

        [Theory]
        [InlineData(DecisionOutcome.Denied, typeof(OperationNotAllowedException))]
        [InlineData(DecisionOutcome.Unavailable, typeof(AuthorizationUnavailableException))]
        [InlineData(DecisionOutcome.SubjectInactive, typeof(UnauthorizedAccessException))]
        public async Task AHighRiskPermissionRevokedDuringTheOperationStopsTheSave(DecisionOutcome outcome, Type expected)
        {
            var check = new HighRiskCommitCheck(new Decides(outcome), new HttpContextAccessor(), NullLogger<HighRiskCommitCheck>.Instance);
            check.Require("PAYROLL.PAYMENT_APPROVE");
            using var context = new MySqlDBContext(_options, Tenant);
            var uow = NewUnitOfWork(context, check);

            await uow.Students.AddAsync(new Students { Name = "A" });
            var error = await Record.ExceptionAsync(() => uow.CompleteAsync());

            Assert.IsType(expected, error);
            Assert.Equal(0, SavedStudents());
        }

        [Fact]
        public async Task AHighRiskPermissionStillHeldLetsTheSaveThrough()
        {
            var check = new HighRiskCommitCheck(new Decides(DecisionOutcome.Granted), new HttpContextAccessor(), NullLogger<HighRiskCommitCheck>.Instance);
            check.Require("PAYROLL.PAYMENT_APPROVE");
            using var context = new MySqlDBContext(_options, Tenant);
            var uow = NewUnitOfWork(context, check);

            await uow.Students.AddAsync(new Students { Name = "A" });
            await uow.CompleteAsync();
            Assert.Equal(1, SavedStudents());
        }

        private sealed class Refuse : ICommitCheck
        {
            public Task EnsureCanCommitAsync(CancellationToken cancellationToken = default) => throw new OperationNotAllowedException();
        }

        private sealed class Decides(DecisionOutcome outcome) : IRequestAuthorization
        {
            public Task<AuthorizationDecision> EvaluateAsync(string permission, bool confirmVersionNow = false, CancellationToken cancellationToken = default) =>
                Task.FromResult(new AuthorizationDecision(outcome, permission, 7, "test"));
            public Task<AuthorizationContextSnapshot> GetContextAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        }
    }
}
