using BuildingBlocks.Authorization.Enforcement;
using Domain.Entities.TimeSheet;
using Modules.Timesheet.Application.Services;
using Modules.Classroom.Application.Services;
using Modules.Timesheet.Application.Commands.CreateTimeSheetSchedule;
using Modules.Timesheet.Application.Commands.DeleteTimeSheetSchedule;
using Xunit;
using InMemoryUnitOfWork = TimeSheetManagement.Tests.CloneWeekTimeSheetScheduleCommandHandlerTests.InMemoryUnitOfWork;
using ClassroomsOf = TimeSheetManagement.Tests.CloneWeekTimeSheetScheduleCommandHandlerTests.ClassroomsOf;

namespace TimeSheetManagement.Tests
{
    /// <summary>
    /// Regression guard for how creating and deleting a teaching schedule creates and removes the session it feeds
    /// (the automatic teacher attendance). Records today's behaviour, including the known gaps listed in
    /// docs/plans/00-current-state-and-roadmap.md (2.5), so later phases change it only on purpose.
    /// </summary>
    public class TimeSheetScheduleCreateDeleteTests
    {
        private static readonly DateTime Day = DateTime.Today.AddDays(14);

        private static async Task<(InMemoryUnitOfWork Uow, Guid ClassroomId, Guid TeacherId)> ClassWithOneSessionAsync()
        {
            var uow = new InMemoryUnitOfWork();
            var teacherId = Guid.NewGuid();
            var classroom = new ClassRoom { Id = Guid.NewGuid(), ClassCode = "C1", ClassName = "Class 1", TeacherId = teacherId, NumberOfStudent = 10, IsActive = true };
            await uow.Classrooms.AddAsync(classroom);

            var lastSession = new TimeSheet { Id = Guid.NewGuid(), Name = "LAST", Date = Day.AddDays(-7), Description = "desc", CreatedDate = DateTime.UtcNow };
            await uow.TimeSheets.AddAsync(lastSession);
            await uow.ClassRoomTimeSheets.AddAsync(new ClassRoomTimeSheet { Id = Guid.NewGuid(), ClassRoomId = classroom.Id, TimeSheetId = lastSession.Id, NumberOfStudent = 7, CreatedDate = DateTime.UtcNow });
            await uow.TimesheetReviews.AddAsync(new TimesheetReview { Id = Guid.NewGuid(), StudentId = Guid.NewGuid(), TimesheetId = lastSession.Id, Review = "ok", Progress = 50, CreatedDate = DateTime.UtcNow });
            return (uow, classroom.Id, teacherId);
        }

        private static CreateTimeSheetScheduleCommand Create(Guid classroomId, Guid teacherId) => new()
        {
            ClassroomId = classroomId, TeacherId = teacherId, ScheduledDate = Day, StartTime = "18:00", EndTime = "19:30", Scope = UnitScope.All
        };

        [Fact]
        public async Task CreatingAScheduleCreatesASessionCopiedFromTheClassLatestSession()
        {
            var (uow, classroomId, teacherId) = await ClassWithOneSessionAsync();

            var id = await new CreateTimeSheetScheduleCommandHandler(uow, new ClassroomsOf(uow), new ClassUnitScope(new ClassroomsOf(uow))).Handle(Create(classroomId, teacherId), CancellationToken.None);

            Assert.NotNull(await uow.TimeSheetSchedules.GetByIdAsync(id));
            var created = (await uow.TimeSheets.GetListByConditionAsync(t => t.Date == Day.Date)).Single();
            Assert.Null(created.CompletedAt);
            var link = (await uow.ClassRoomTimeSheets.GetListByConditionAsync(x => x.TimeSheetId == created.Id)).Single();
            Assert.Equal(7, link.NumberOfStudent);          // copied from the latest session, not the class size
            Assert.Null(link.TeacherId);                    // the class teacher: no substitute is stored
            Assert.Single(await uow.TimesheetReviews.GetListByConditionAsync(r => r.TimesheetId == created.Id));
            Assert.Equal(1, uow.CompleteAsyncCallCount);
        }

        [Fact]
        public async Task ADifferentTeacherOnTheScheduleIsStoredAsSubstitute()
        {
            var (uow, classroomId, _) = await ClassWithOneSessionAsync();
            var substitute = Guid.NewGuid();

            await new CreateTimeSheetScheduleCommandHandler(uow, new ClassroomsOf(uow), new ClassUnitScope(new ClassroomsOf(uow))).Handle(Create(classroomId, substitute), CancellationToken.None);

            var created = (await uow.TimeSheets.GetListByConditionAsync(t => t.Date == Day.Date)).Single();
            Assert.Equal(substitute, (await uow.ClassRoomTimeSheets.GetListByConditionAsync(x => x.TimeSheetId == created.Id)).Single().TeacherId);
        }

        [Fact]
        public async Task AClassWithoutAnEarlierSessionGetsNoSession()
        {
            var uow = new InMemoryUnitOfWork();
            var teacherId = Guid.NewGuid();
            var classroom = new ClassRoom { Id = Guid.NewGuid(), ClassCode = "C2", ClassName = "New", TeacherId = teacherId, IsActive = true };
            await uow.Classrooms.AddAsync(classroom);

            await new CreateTimeSheetScheduleCommandHandler(uow, new ClassroomsOf(uow), new ClassUnitScope(new ClassroomsOf(uow))).Handle(Create(classroom.Id, teacherId), CancellationToken.None);

            Assert.Single(await uow.TimeSheetSchedules.GetListByConditionAsync(_ => true));
            Assert.Empty(await uow.TimeSheets.GetListByConditionAsync(_ => true));
        }

        [Fact]
        public async Task CreatingTheSameScheduleTwiceCreatesTwoSessions()
        {
            // Known gap (no source key): later phases add idempotency on purpose.
            var (uow, classroomId, teacherId) = await ClassWithOneSessionAsync();
            var handler = new CreateTimeSheetScheduleCommandHandler(uow, new ClassroomsOf(uow), new ClassUnitScope(new ClassroomsOf(uow)));

            await handler.Handle(Create(classroomId, teacherId), CancellationToken.None);
            await handler.Handle(Create(classroomId, teacherId), CancellationToken.None);

            Assert.Equal(2, (await uow.TimeSheetSchedules.GetListByConditionAsync(_ => true)).Count);
            Assert.Equal(2, (await uow.TimeSheets.GetListByConditionAsync(t => t.Date == Day.Date)).Count);
        }

        [Fact]
        public async Task DeletingAScheduleDeactivatesItAndRemovesTheSessionOfThatClassAndDay()
        {
            var (uow, classroomId, teacherId) = await ClassWithOneSessionAsync();
            var id = await new CreateTimeSheetScheduleCommandHandler(uow, new ClassroomsOf(uow), new ClassUnitScope(new ClassroomsOf(uow))).Handle(Create(classroomId, teacherId), CancellationToken.None);
            var session = (await uow.TimeSheets.GetListByConditionAsync(t => t.Date == Day.Date)).Single();

            var deleted = await new DeleteTimeSheetScheduleCommandHandler(uow, new ClassUnitScope(new ClassroomsOf(uow))).Handle(new DeleteTimeSheetScheduleCommand { Id = id, Scope = UnitScope.All }, CancellationToken.None);

            Assert.True(deleted);
            Assert.False((await uow.TimeSheetSchedules.GetByIdAsync(id)).IsActive);
            Assert.Null(await uow.TimeSheets.GetByIdAsync(session.Id));
            Assert.Empty(await uow.ClassRoomTimeSheets.GetListByConditionAsync(x => x.TimeSheetId == session.Id));
            Assert.Empty(await uow.TimesheetReviews.GetListByConditionAsync(r => r.TimesheetId == session.Id));
            Assert.Single(await uow.TimeSheets.GetListByConditionAsync(_ => true)); // the earlier session stays
        }

        [Fact]
        public async Task DeletingAScheduleAlsoRemovesAConfirmedSession()
        {
            // Known gap R6: no lock or completion check on delete. Recorded so the fix in a later phase is deliberate.
            var (uow, classroomId, teacherId) = await ClassWithOneSessionAsync();
            var id = await new CreateTimeSheetScheduleCommandHandler(uow, new ClassroomsOf(uow), new ClassUnitScope(new ClassroomsOf(uow))).Handle(Create(classroomId, teacherId), CancellationToken.None);
            var session = (await uow.TimeSheets.GetListByConditionAsync(t => t.Date == Day.Date)).Single();
            session.CompletedAt = DateTime.UtcNow;

            await new DeleteTimeSheetScheduleCommandHandler(uow, new ClassUnitScope(new ClassroomsOf(uow))).Handle(new DeleteTimeSheetScheduleCommand { Id = id, Scope = UnitScope.All }, CancellationToken.None);

            Assert.Null(await uow.TimeSheets.GetByIdAsync(session.Id));
        }

        [Fact]
        public async Task DeletingAnUnknownScheduleReturnsFalse() =>
            Assert.False(await new DeleteTimeSheetScheduleCommandHandler(new InMemoryUnitOfWork(), new ClassUnitScope(new ClassroomsOf(new InMemoryUnitOfWork())))
                .Handle(new DeleteTimeSheetScheduleCommand { Id = Guid.NewGuid(), Scope = UnitScope.All }, CancellationToken.None));
    }
}
