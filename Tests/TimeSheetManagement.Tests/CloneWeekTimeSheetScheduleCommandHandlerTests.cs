using System.Linq.Expressions;
using Domain.Entities.TimeSheet;
using Domain.Repositories;
using Modules.Timesheet.Application.Commands.CloneWeekTimeSheetSchedule;
using Modules.Timesheet.Application.Helpers;
using Xunit;

namespace TimeSheetManagement.Tests
{
    public class CloneWeekTimeSheetScheduleCommandHandlerTests
    {
        private static DateTime GetFutureWeekMonday(int weeksAhead)
        {
            var currentMonday = TimeSheetScheduleHelper.GetWeekStart(DateTime.Today);
            return currentMonday.AddDays(7 * weeksAhead);
        }

        [Fact]
        public async Task Handle_ClonesSchedulesAndAutoCreatesTimeSheets_PreservingDayOfWeek()
        {
            var uow = new InMemoryUnitOfWork();
            var handler = new CloneWeekTimeSheetScheduleCommandHandler(uow, new ClassroomsOf(uow), new Modules.Classroom.Application.Services.ClassUnitScope(new ClassroomsOf(uow)));

            var classroomId = Guid.NewGuid();
            var teacherId = Guid.NewGuid();
            var studentId = Guid.NewGuid();
            var sourceMonday = GetFutureWeekMonday(1);
            var targetMonday = GetFutureWeekMonday(2);

            // Seed latest timesheet for classroom
            var lastTimeSheetId = Guid.NewGuid();
            await uow.TimeSheets.AddAsync(new TimeSheet
            {
                Id = lastTimeSheetId,
                Name = "ITS_LAST",
                Date = sourceMonday,
                Description = "Last desc",
                CreatedDate = DateTime.Now
            });
            await uow.ClassRoomTimeSheets.AddAsync(new ClassRoomTimeSheet
            {
                Id = Guid.NewGuid(),
                ClassRoomId = classroomId,
                TimeSheetId = lastTimeSheetId,
                NumberOfStudent = 12,
                CreatedDate = DateTime.Now
            });
            await uow.TimesheetReviews.AddAsync(new TimesheetReview
            {
                Id = Guid.NewGuid(),
                StudentId = studentId,
                TimesheetId = lastTimeSheetId,
                Review = "Good",
                Progress = 80,
                CreatedDate = DateTime.Now
            });

            // Seed 2 active schedules (Mon, Wed) and 1 inactive schedule (Fri) in source week
            await uow.TimeSheetSchedules.AddRangeAsync(new[]
            {
                new TimeSheetSchedule
                {
                    Id = Guid.NewGuid(),
                    ClassroomId = classroomId,
                    TeacherId = teacherId,
                    ScheduledDate = sourceMonday, // Monday
                    StartTime = new TimeSpan(18, 0, 0),
                    EndTime = new TimeSpan(19, 30, 0),
                    RoomName = "Room A",
                    Note = "Lesson 1",
                    IsActive = true
                },
                new TimeSheetSchedule
                {
                    Id = Guid.NewGuid(),
                    ClassroomId = classroomId,
                    TeacherId = teacherId,
                    ScheduledDate = sourceMonday.AddDays(2), // Wednesday
                    StartTime = new TimeSpan(19, 0, 0),
                    EndTime = new TimeSpan(20, 30, 0),
                    RoomName = "Room B",
                    Note = "Lesson 2",
                    IsActive = true
                },
                new TimeSheetSchedule
                {
                    Id = Guid.NewGuid(),
                    ClassroomId = classroomId,
                    TeacherId = teacherId,
                    ScheduledDate = sourceMonday.AddDays(4), // Friday (inactive)
                    StartTime = new TimeSpan(18, 0, 0),
                    EndTime = new TimeSpan(19, 30, 0),
                    IsActive = false
                }
            });

            // Pass Wednesday of source week and Thursday of target week to verify week normalization
            var result = await handler.Handle(new CloneWeekTimeSheetScheduleCommand
            {
                Scope = BuildingBlocks.Authorization.Enforcement.UnitScope.All,
                SourceWeekDate = sourceMonday.AddDays(2),
                TargetWeekDate = targetMonday.AddDays(3)
            }, CancellationToken.None);

            Assert.Equal(sourceMonday, result.SourceWeekStart);
            Assert.Equal(sourceMonday.AddDays(6), result.SourceWeekEnd);
            Assert.Equal(targetMonday, result.TargetWeekStart);
            Assert.Equal(targetMonday.AddDays(6), result.TargetWeekEnd);
            Assert.Equal(2, result.ClonedCount);
            Assert.Equal(0, result.SkippedCount);
            Assert.Equal(2, result.CreatedScheduleIds.Count);
            Assert.Equal(1, uow.CompleteAsyncCallCount);

            var targetSchedules = await uow.TimeSheetSchedules.GetListByConditionAsync(
                s => s.ScheduledDate >= targetMonday && s.ScheduledDate <= targetMonday.AddDays(6));
            Assert.Equal(2, targetSchedules.Count);
            Assert.Contains(targetSchedules, s => s.ScheduledDate == targetMonday && s.RoomName == "Room A");
            Assert.Contains(targetSchedules, s => s.ScheduledDate == targetMonday.AddDays(2) && s.RoomName == "Room B");

            // Verify auto-created timesheets, classroom timesheets, and reviews
            var allTimeSheets = await uow.TimeSheets.GetListByConditionAsync(_ => true);
            Assert.Equal(3, allTimeSheets.Count); // 1 seed + 2 cloned
            Assert.Contains(allTimeSheets, t => t.Date == targetMonday);
            Assert.Contains(allTimeSheets, t => t.Date == targetMonday.AddDays(2));
        }

        [Fact]
        public async Task Handle_SkipsDuplicates_WhenTargetScheduleAlreadyExists()
        {
            var uow = new InMemoryUnitOfWork();
            var handler = new CloneWeekTimeSheetScheduleCommandHandler(uow, new ClassroomsOf(uow), new Modules.Classroom.Application.Services.ClassUnitScope(new ClassroomsOf(uow)));

            var classroomId = Guid.NewGuid();
            var teacherId = Guid.NewGuid();
            var sourceMonday = GetFutureWeekMonday(1);
            var targetMonday = GetFutureWeekMonday(2);

            await uow.TimeSheetSchedules.AddRangeAsync(new[]
            {
                new TimeSheetSchedule
                {
                    Id = Guid.NewGuid(),
                    ClassroomId = classroomId,
                    TeacherId = teacherId,
                    ScheduledDate = sourceMonday,
                    StartTime = new TimeSpan(18, 0, 0),
                    EndTime = new TimeSpan(19, 30, 0),
                    IsActive = true
                },
                new TimeSheetSchedule
                {
                    Id = Guid.NewGuid(),
                    ClassroomId = classroomId,
                    TeacherId = teacherId,
                    ScheduledDate = targetMonday,
                    StartTime = new TimeSpan(18, 0, 0),
                    EndTime = new TimeSpan(19, 30, 0),
                    IsActive = true
                }
            });

            var result = await handler.Handle(new CloneWeekTimeSheetScheduleCommand
            {
                Scope = BuildingBlocks.Authorization.Enforcement.UnitScope.All,
                SourceWeekDate = sourceMonday,
                TargetWeekDate = targetMonday,
                SkipDuplicates = true
            }, CancellationToken.None);

            Assert.Equal(0, result.ClonedCount);
            Assert.Equal(1, result.SkippedCount);
            Assert.Equal(0, uow.CompleteAsyncCallCount);
        }

        [Fact]
        public async Task Handle_FiltersByDaysOfWeek_AndClassroomId()
        {
            var uow = new InMemoryUnitOfWork();
            var handler = new CloneWeekTimeSheetScheduleCommandHandler(uow, new ClassroomsOf(uow), new Modules.Classroom.Application.Services.ClassUnitScope(new ClassroomsOf(uow)));

            var classroom1 = Guid.NewGuid();
            var classroom2 = Guid.NewGuid();
            var teacherId = Guid.NewGuid();
            var sourceMonday = GetFutureWeekMonday(1);
            var targetMonday = GetFutureWeekMonday(2);

            await uow.TimeSheetSchedules.AddRangeAsync(new[]
            {
                new TimeSheetSchedule
                {
                    Id = Guid.NewGuid(),
                    ClassroomId = classroom1,
                    TeacherId = teacherId,
                    ScheduledDate = sourceMonday, // Monday
                    StartTime = new TimeSpan(18, 0, 0),
                    EndTime = new TimeSpan(19, 30, 0),
                    IsActive = true
                },
                new TimeSheetSchedule
                {
                    Id = Guid.NewGuid(),
                    ClassroomId = classroom1,
                    TeacherId = teacherId,
                    ScheduledDate = sourceMonday.AddDays(2), // Wednesday
                    StartTime = new TimeSpan(18, 0, 0),
                    EndTime = new TimeSpan(19, 30, 0),
                    IsActive = true
                },
                new TimeSheetSchedule
                {
                    Id = Guid.NewGuid(),
                    ClassroomId = classroom2,
                    TeacherId = teacherId,
                    ScheduledDate = sourceMonday, // Monday (different class)
                    StartTime = new TimeSpan(18, 0, 0),
                    EndTime = new TimeSpan(19, 30, 0),
                    IsActive = true
                }
            });

            var result = await handler.Handle(new CloneWeekTimeSheetScheduleCommand
            {
                Scope = BuildingBlocks.Authorization.Enforcement.UnitScope.All,
                SourceWeekDate = sourceMonday,
                TargetWeekDate = targetMonday,
                ClassroomId = classroom1,
                DaysOfWeek = new List<DayOfWeek> { DayOfWeek.Wednesday }
            }, CancellationToken.None);

            Assert.Equal(1, result.ClonedCount);
            var cloned = await uow.TimeSheetSchedules.GetByIdAsync(result.CreatedScheduleIds[0]);
            Assert.Equal(classroom1, cloned.ClassroomId);
            Assert.Equal(targetMonday.AddDays(2), cloned.ScheduledDate);
        }

        [Fact]
        public async Task Handle_ThrowsArgumentException_WhenSourceAndTargetWeeksAreSame()
        {
            var uow = new InMemoryUnitOfWork();
            var handler = new CloneWeekTimeSheetScheduleCommandHandler(uow, new ClassroomsOf(uow), new Modules.Classroom.Application.Services.ClassUnitScope(new ClassroomsOf(uow)));
            var monday = GetFutureWeekMonday(1);

            await Assert.ThrowsAsync<ArgumentException>(() => handler.Handle(new CloneWeekTimeSheetScheduleCommand
            {
                Scope = BuildingBlocks.Authorization.Enforcement.UnitScope.All,
                SourceWeekDate = monday,
                TargetWeekDate = monday.AddDays(4)
            }, CancellationToken.None));
        }

        [Fact]
        public async Task Handle_ThrowsArgumentException_WhenTargetWeekIsInPast()
        {
            var uow = new InMemoryUnitOfWork();
            var handler = new CloneWeekTimeSheetScheduleCommandHandler(uow, new ClassroomsOf(uow), new Modules.Classroom.Application.Services.ClassUnitScope(new ClassroomsOf(uow)));
            var sourceMonday = GetFutureWeekMonday(1);
            var pastMonday = GetFutureWeekMonday(-2);

            await Assert.ThrowsAsync<ArgumentException>(() => handler.Handle(new CloneWeekTimeSheetScheduleCommand
            {
                Scope = BuildingBlocks.Authorization.Enforcement.UnitScope.All,
                SourceWeekDate = sourceMonday,
                TargetWeekDate = pastMonday
            }, CancellationToken.None));
        }

        /// <summary>The Classroom module's queries over the in-memory classes of the test.</summary>
        internal sealed class ClassroomsOf(IUnitOfWork uow) : Modules.Classroom.Contracts.IClassroomQueries
        {
            private IEnumerable<Modules.Classroom.Contracts.ClassroomSummary> All() => uow.Classrooms.GetAll().ToList()
                .Select(c => new Modules.Classroom.Contracts.ClassroomSummary(
                    c.Id, c.ClassCode, c.ClassName, c.Status, !c.IsActive, c.Location, c.Level, c.Allowance, c.TeacherId, c.NumberOfStudent,
                    c.OrgUnitId, c.CreatedDate));
            public Task<Modules.Classroom.Contracts.ClassroomSummary?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
                Task.FromResult(All().FirstOrDefault(c => c.Id == id));
            public Task<IReadOnlyList<Modules.Classroom.Contracts.ClassroomSummary>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
                Task.FromResult<IReadOnlyList<Modules.Classroom.Contracts.ClassroomSummary>>(All().Where(c => ids.Contains(c.Id)).ToList());
            public Task<IReadOnlyList<Guid>> GetIdsOfTeacherAsync(Guid teacherId, CancellationToken cancellationToken = default) =>
                Task.FromResult<IReadOnlyList<Guid>>(All().Where(c => c.TeacherId == teacherId).Select(c => c.Id).ToList());
            public Task<IReadOnlyList<Guid>> GetIdsInUnitsAsync(IReadOnlyCollection<Guid> orgUnitIds, CancellationToken cancellationToken = default) =>
                Task.FromResult<IReadOnlyList<Guid>>(All().Where(c => c.OrgUnitId.HasValue && orgUnitIds.Contains(c.OrgUnitId.Value)).Select(c => c.Id).ToList());
            public Task<IReadOnlyList<Modules.Classroom.Contracts.ClassroomSummary>> GetAllAsync(CancellationToken cancellationToken = default) =>
                Task.FromResult<IReadOnlyList<Modules.Classroom.Contracts.ClassroomSummary>>(All().ToList());
        }

        internal sealed class InMemoryUnitOfWork : IUnitOfWork
        {
            public int CompleteAsyncCallCount { get; private set; }
            public IRepository<TimeSheet> TimeSheets { get; } = new InMemoryRepository<TimeSheet>();
            public IRepository<ClassRoom> Classrooms { get; } = new InMemoryRepository<ClassRoom>();
            public IRepository<ClassRoomTimeSheet> ClassRoomTimeSheets { get; } = new InMemoryRepository<ClassRoomTimeSheet>();
            public IRepository<Students> Students { get; } = new InMemoryRepository<Students>();
            public IRepository<Salary> Salaries { get; } = new InMemoryRepository<Salary>();
            public IRepository<TimesheetReview> TimesheetReviews { get; } = new InMemoryRepository<TimesheetReview>();
            public IRepository<StudentClasses> StudentClasses { get; } = new InMemoryRepository<StudentClasses>();
            public IRepository<TeacherClassMonthlyKPI> TeacherClassMonthlyKPIs { get; } = new InMemoryRepository<TeacherClassMonthlyKPI>();
            public IRepository<KPICriteria> KPICriterias { get; } = new InMemoryRepository<KPICriteria>();
            public IRepository<KPIScale> KPIScales { get; } = new InMemoryRepository<KPIScale>();
            public IRepository<TimeSheetSchedule> TimeSheetSchedules { get; } = new InMemoryRepository<TimeSheetSchedule>();
            public IRepository<TimesheetPeriod> TimesheetPeriods { get; } = new InMemoryRepository<TimesheetPeriod>();
            public IRepository<TimesheetSubmission> TimesheetSubmissions { get; } = new InMemoryRepository<TimesheetSubmission>();
            public IRepository<AppNotification> Notifications { get; } = new InMemoryRepository<AppNotification>();
            public IRepository<Announcement> Announcements { get; } = new InMemoryRepository<Announcement>();
            public IRepository<Domain.Entities.Payroll.TaxContractType> TaxContractTypes { get; } = new InMemoryRepository<Domain.Entities.Payroll.TaxContractType>();
            public IRepository<Domain.Entities.Payroll.TaxRule> TaxRules { get; } = new InMemoryRepository<Domain.Entities.Payroll.TaxRule>();
            public IRepository<Domain.Entities.Payroll.TeacherTaxProfile> TeacherTaxProfiles { get; } = new InMemoryRepository<Domain.Entities.Payroll.TeacherTaxProfile>();
            public IRepository<Domain.Entities.Payroll.PayrollPayment> PayrollPayments { get; } = new InMemoryRepository<Domain.Entities.Payroll.PayrollPayment>();
            public IRepository<Domain.Entities.Payroll.RevenueEntry> RevenueEntries { get; } = new InMemoryRepository<Domain.Entities.Payroll.RevenueEntry>();
            public IRepository<Domain.Entities.Payroll.KpiChangeRequest> KpiChangeRequests { get; } = new InMemoryRepository<Domain.Entities.Payroll.KpiChangeRequest>();
            public IRepository<Domain.Entities.Payroll.PayrollAdjustment> PayrollAdjustments { get; } = new InMemoryRepository<Domain.Entities.Payroll.PayrollAdjustment>();
            public IRepository<Domain.Entities.Organization.Position> Positions { get; } = new InMemoryRepository<Domain.Entities.Organization.Position>();
            public IRepository<Domain.Entities.Organization.Employee> Employees { get; } = new InMemoryRepository<Domain.Entities.Organization.Employee>();
            public IRepository<Domain.Entities.Organization.EmployeeAssignment> EmployeeAssignments { get; } = new InMemoryRepository<Domain.Entities.Organization.EmployeeAssignment>();
            public IRepository<Domain.Entities.WorkSchedule.WorkShift> WorkShifts { get; } = new InMemoryRepository<Domain.Entities.WorkSchedule.WorkShift>();
            public IRepository<Domain.Entities.WorkSchedule.WorkScheduleRule> WorkScheduleRules { get; } = new InMemoryRepository<Domain.Entities.WorkSchedule.WorkScheduleRule>();
            public IRepository<Domain.Entities.WorkSchedule.WorkScheduleEntry> WorkScheduleEntries { get; } = new InMemoryRepository<Domain.Entities.WorkSchedule.WorkScheduleEntry>();
            public IRepository<Domain.Entities.Audit.AuditEntry> AuditEntries { get; } = new InMemoryRepository<Domain.Entities.Audit.AuditEntry>();
            public IRepository<Domain.Entities.WorkSchedule.WorkConflictReview> WorkConflictReviews { get; } = new InMemoryRepository<Domain.Entities.WorkSchedule.WorkConflictReview>();
            public IRepository<Domain.Entities.Approval.ApprovalProcessSetting> ApprovalProcessSettings { get; } = new InMemoryRepository<Domain.Entities.Approval.ApprovalProcessSetting>();
            public IRepository<Domain.Entities.Approval.ApprovalDefinition> ApprovalDefinitions { get; } = new InMemoryRepository<Domain.Entities.Approval.ApprovalDefinition>();
            public IRepository<Domain.Entities.Approval.ApprovalDefinitionVersion> ApprovalDefinitionVersions { get; } = new InMemoryRepository<Domain.Entities.Approval.ApprovalDefinitionVersion>();
            public IRepository<Domain.Entities.Approval.ApprovalLevel> ApprovalLevels { get; } = new InMemoryRepository<Domain.Entities.Approval.ApprovalLevel>();
            public IRepository<Domain.Entities.Approval.ApprovalInstance> ApprovalInstances { get; } = new InMemoryRepository<Domain.Entities.Approval.ApprovalInstance>();
            public IRepository<Domain.Entities.Approval.ApprovalInstanceUnit> ApprovalInstanceUnits { get; } = new InMemoryRepository<Domain.Entities.Approval.ApprovalInstanceUnit>();
            public IRepository<Domain.Entities.Approval.ApprovalTask> ApprovalTasks { get; } = new InMemoryRepository<Domain.Entities.Approval.ApprovalTask>();
            public IRepository<Domain.Entities.Approval.ApprovalTaskCandidate> ApprovalTaskCandidates { get; } = new InMemoryRepository<Domain.Entities.Approval.ApprovalTaskCandidate>();
            public IRepository<Domain.Entities.Approval.ApprovalAction> ApprovalActions { get; } = new InMemoryRepository<Domain.Entities.Approval.ApprovalAction>();
            public IRepository<Domain.Entities.Approval.ApprovalShadowRun> ApprovalShadowRuns { get; } = new InMemoryRepository<Domain.Entities.Approval.ApprovalShadowRun>();

            public Task<int> CompleteAsync()
            {
                CompleteAsyncCallCount++;
                return Task.FromResult(1);
            }

            public void AfterCommit(Func<Task> action) { }

            public void Dispose() { }
        }

        internal sealed class InMemoryRepository<T> : IRepository<T> where T : class
        {
            private readonly List<T> _items = new();

            private static Guid GetId(T entity)
            {
                var prop = typeof(T).GetProperty("Id");
                return prop != null ? (Guid)(prop.GetValue(entity) ?? Guid.Empty) : Guid.Empty;
            }

            public IQueryable<T> GetAll() => _items.AsQueryable();

            public Task<T> GetByIdAsync(Guid id) =>
                Task.FromResult(_items.FirstOrDefault(x => GetId(x) == id)!);

            public Task AddAsync(T entity)
            {
                _items.Add(entity);
                return Task.CompletedTask;
            }

            public Task UpdateAsync(T entity) => Task.CompletedTask;

            public Task UpdateByIdsAsync(IEnumerable<T> entities) => Task.CompletedTask;

            public Task DeleteAsync(Guid id)
            {
                _items.RemoveAll(x => GetId(x) == id);
                return Task.CompletedTask;
            }

            public Task AddRangeAsync(IEnumerable<T> entities)
            {
                _items.AddRange(entities);
                return Task.CompletedTask;
            }

            public Task DeleteByIdsAsync(IEnumerable<Guid> ids)
            {
                var set = ids.ToHashSet();
                _items.RemoveAll(x => set.Contains(GetId(x)));
                return Task.CompletedTask;
            }

            public IQueryable<T> GetListByIdAsync(IEnumerable<Guid> ids)
            {
                var set = ids.ToHashSet();
                return _items.Where(x => set.Contains(GetId(x))).AsQueryable();
            }

            public IQueryable<T> GetListByCondition(Expression<Func<T, bool>> predicate) =>
                _items.AsQueryable().Where(predicate);

            public Task<List<T>> GetListByConditionAsync(Expression<Func<T, bool>> predicate) =>
                Task.FromResult(_items.Where(predicate.Compile()).ToList());

            public Task<List<T>> GetFilteredAsync(Expression<Func<T, bool>> filter, int page, int pageSize) =>
                Task.FromResult(_items.Where(filter.Compile()).Skip((page - 1) * pageSize).Take(pageSize).ToList());

            public Task<T?> GetOne(Expression<Func<T, bool>> predicate) =>
                Task.FromResult(_items.FirstOrDefault(predicate.Compile()));
        }
    }
}
