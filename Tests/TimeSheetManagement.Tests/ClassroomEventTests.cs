using Domain.Entities.TimeSheet;
using Domain.Enums;
using MediatR;
using Modules.Classroom.Application.Commands.DeleteClassroom;
using Modules.Classroom.Application.Commands.UpdateClassrooms;
using Modules.Classroom.Contracts;
using Modules.Student.Application.EventHandlers;
using Modules.Timesheet.Application.EventHandlers;
using TimeSheetManagement.Tests.Payroll;
using Xunit;

namespace TimeSheetManagement.Tests
{
    /// <summary>A class change reaches Timesheet and Student through events, saved with the class change.</summary>
    public class ClassroomEventTests
    {
        private readonly PayrollUnitOfWork _uow = new();
        private readonly Recorder _published = new();
        private readonly ClassRoom _class = new() { ClassCode = "A1", ClassName = "Lớp A1", Level = LevelEnums.PrimarySchool, TeacherId = Guid.NewGuid() };

        public ClassroomEventTests() => _uow.Classrooms.As().Items.Add(_class);

        private UpdateClassroomCommand Update(LevelEnums level, Guid? teacherId = null) => new()
        {
            Id = _class.Id, ClassCode = _class.ClassCode, ClassName = _class.ClassName, Level = level, TeacherId = teacherId,
            Scope = BuildingBlocks.Authorization.Enforcement.UnitScope.All,
        };

        [Fact]
        public async Task ChangingTheLevelAndTeacherRaisesBothEventsAndSavesOnce()
        {
            var newTeacher = Guid.NewGuid();
            Assert.True(await new UpdateClassroomCommandHandler(_uow, _published).Handle(Update(LevelEnums.SecondarySchool, newTeacher), default));

            Assert.Contains(new ClassroomLevelChanged(_class.Id, LevelEnums.PrimarySchool, LevelEnums.SecondarySchool), _published.Events);
            Assert.Contains(new ClassroomTeacherChanged(_class.Id, newTeacher), _published.Events);
            Assert.Equal(1, _uow.Completed);
        }

        [Fact]
        public async Task KeepingTheLevelRaisesNoLevelEvent()
        {
            await new UpdateClassroomCommandHandler(_uow, _published).Handle(Update(LevelEnums.PrimarySchool), default);
            Assert.Empty(_published.Events);
        }

        [Fact]
        public async Task DeletingAClassRaisesClassroomDeleted()
        {
            Assert.True(await new DeleteClassroomByIdCommandHandler(_uow, _published).Handle(new DeleteClassroomByIdCommand { Id = _class.Id, Scope = BuildingBlocks.Authorization.Enforcement.UnitScope.All }, default));
            Assert.Equal(new ClassroomDeleted(_class.Id), Assert.Single(_published.Events));
            Assert.False(_class.IsActive);
        }

        [Fact]
        public async Task TaughtSessionsKeepTheOldLevelAndLaterOnesFollowTheClass()
        {
            var taught = Session(DateTime.Today.AddDays(-3));
            var planned = Session(DateTime.Today.AddDays(5));
            var frozenBefore = Session(DateTime.Today.AddDays(-10), LevelEnums.HighSchool);

            await new FreezeLevelOfTaughtSessions(_uow).Handle(new ClassroomLevelChanged(_class.Id, LevelEnums.PrimarySchool, LevelEnums.SecondarySchool), default);

            Assert.Equal(LevelEnums.PrimarySchool, taught.Level);
            Assert.Null(planned.Level);
            Assert.Equal(LevelEnums.HighSchool, frozenBefore.Level);   // already fixed: left alone
        }

        [Fact]
        public async Task EnrolmentsFollowTheTeacherAndEndWithTheClass()
        {
            var active = new StudentClasses { ClassId = _class.Id, StudentId = Guid.NewGuid() };
            var ended = new StudentClasses { ClassId = _class.Id, StudentId = Guid.NewGuid(), IsActive = false };
            var otherClass = new StudentClasses { ClassId = Guid.NewGuid(), StudentId = Guid.NewGuid() };
            _uow.StudentClasses.As().Items.AddRange(new[] { active, ended, otherClass });
            var teacher = Guid.NewGuid();

            await new SetEnrolmentTeacher(_uow).Handle(new ClassroomTeacherChanged(_class.Id, teacher), default);
            Assert.Equal(teacher, active.TeacherId);
            Assert.Null(ended.TeacherId);

            await new EndEnrolmentsOfDeletedClass(_uow).Handle(new ClassroomDeleted(_class.Id), default);
            Assert.False(active.IsActive);
            Assert.True(otherClass.IsActive);
        }

        private ClassRoomTimeSheet Session(DateTime date, LevelEnums? level = null)
        {
            var ts = new TimeSheet { Date = date };
            var link = new ClassRoomTimeSheet { ClassRoomId = _class.Id, TimeSheetId = ts.Id, Level = level };
            _uow.TimeSheets.As().Items.Add(ts);
            _uow.ClassRoomTimeSheets.As().Items.Add(link);
            return link;
        }

        private sealed class Recorder : IPublisher
        {
            public readonly List<object> Events = new();
            public Task Publish(object notification, CancellationToken cancellationToken = default) { Events.Add(notification); return Task.CompletedTask; }
            public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default) where TNotification : INotification
            {
                Events.Add(notification!);
                return Task.CompletedTask;
            }
        }
    }
}
