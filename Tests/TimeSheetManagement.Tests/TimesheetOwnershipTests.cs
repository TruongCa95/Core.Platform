using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Entities.TimeSheet;
using Domain.Enums;
using Modules.Classroom.Application.Services;
using Modules.Timesheet.Application.Commands.DeleteTimesheet;
using Modules.Timesheet.Application.Services;
using TimeSheetManagement.Tests.Payroll;
using Xunit;

namespace TimeSheetManagement.Tests
{
    /// <summary>
    /// A timesheet session belongs to the teacher who taught it (the substitute, else the class's teacher): only they,
    /// or someone with TIMESHEET.VIEW_ALL, change it, and only while the month is open for that owner.
    /// </summary>
    public class TimesheetOwnershipTests
    {
        private static readonly Guid An = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
        private static readonly Guid Binh = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
        private static readonly Guid Manager = Guid.Parse("cccccccc-0000-0000-0000-000000000003");
        private static readonly DateTime December = new(2026, 12, 10);

        private readonly PayrollUnitOfWork _uow = new();
        private readonly ClassRoom _ansClass;
        private readonly ClassRoom _binhsClass;

        public TimesheetOwnershipTests()
        {
            _ansClass = new ClassRoom { ClassCode = "A1", ClassName = "Lớp của An", TeacherId = An };
            _binhsClass = new ClassRoom { ClassCode = "B1", ClassName = "Lớp của Bình", TeacherId = Binh };
            _uow.Repo<ClassRoom>().Items.Add(_ansClass);
            _uow.Repo<ClassRoom>().Items.Add(_binhsClass);
        }

        private TimesheetLockGuard Guard(Guid user, params string[] grants) =>
            new(_uow, new User(user), new Grants(grants), new ClassroomQueries(_uow));

        private static TimesheetSessionRef Session(ClassRoom cls, Guid? substitute = null) => new(December, cls.Id, substitute);

        private void Submitted(Guid teacher) =>
            _uow.Repo<TimesheetSubmission>().Items.Add(new TimesheetSubmission
            {
                TeacherId = teacher, Year = 2026, Month = 12, Status = TimesheetSubmissionStatus.Submitted,
            });

        [Fact]
        public async Task ATeacherChangesTheirOwnSessions()
        {
            await Guard(An).EnsureCanChangeAsync(new[] { Session(_ansClass) });
            // Standing in for Bình in his class makes the session An's.
            await Guard(An).EnsureCanChangeAsync(new[] { Session(_binhsClass, substitute: An) });
        }

        [Fact]
        public async Task ATeacherCannotChangeAnotherTeachersSession()
        {
            await Assert.ThrowsAsync<OperationNotAllowedException>(() => Guard(An).EnsureCanChangeAsync(new[] { Session(_binhsClass) }));
            // The class's own teacher does not own a session someone else taught as a substitute.
            await Assert.ThrowsAsync<OperationNotAllowedException>(() => Guard(An).EnsureCanChangeAsync(new[] { Session(_ansClass, substitute: Binh) }));
            // One foreign session in the change is enough to refuse all of it.
            await Assert.ThrowsAsync<OperationNotAllowedException>(() =>
                Guard(An).EnsureCanChangeAsync(new[] { Session(_ansClass), Session(_binhsClass) }));
        }

        [Fact]
        public async Task ASessionWithoutAClassBelongsToNobody()
        {
            var orphan = new TimesheetSessionRef(December, Guid.Empty, null);
            await Assert.ThrowsAsync<OperationNotAllowedException>(() => Guard(An).EnsureCanChangeAsync(new[] { orphan }));
            await Guard(Manager, "TIMESHEET.VIEW_ALL").EnsureCanChangeAsync(new[] { orphan });
        }

        [Fact]
        public async Task AManagerChangesOthersSessionsOnlyWhileTheMonthIsOpenForTheOwner()
        {
            var manager = Guard(Manager, "TIMESHEET.VIEW_ALL");
            await manager.EnsureCanChangeAsync(new[] { Session(_binhsClass) });

            // Bình handed the month in: it is closed for his sessions, whoever makes the change...
            Submitted(Binh);
            var error = await Assert.ThrowsAsync<TimesheetLockedException>(() => manager.EnsureCanChangeAsync(new[] { Session(_binhsClass) }));
            Assert.Contains("Giáo viên của buổi dạy đã submit", error.Message);
            // ...but not for An's, and LOCKED_EDIT still allows it.
            await manager.EnsureCanChangeAsync(new[] { Session(_ansClass) });
            await Guard(Manager, "TIMESHEET.VIEW_ALL", "TIMESHEET.LOCKED_EDIT").EnsureCanChangeAsync(new[] { Session(_binhsClass) });
        }

        [Fact]
        public async Task ATeachersOwnSubmittedMonthIsClosedForThem()
        {
            Submitted(An);
            var error = await Assert.ThrowsAsync<TimesheetLockedException>(() => Guard(An).EnsureCanChangeAsync(new[] { Session(_ansClass) }));
            Assert.Contains("Bạn đã submit", error.Message);
        }

        [Fact]
        public async Task DeletingAnotherTeachersTimesheetChangesNothing()
        {
            var timesheet = new TimeSheet { Date = December };
            _uow.TimeSheets.As().Items.Add(timesheet);
            _uow.ClassRoomTimeSheets.As().Items.Add(new ClassRoomTimeSheet { TimeSheetId = timesheet.Id, ClassRoomId = _binhsClass.Id, NumberOfStudent = 3 });

            var handler = new DeleteTimesheetByIdCommandHandler(_uow, Guard(An));
            await Assert.ThrowsAsync<OperationNotAllowedException>(() => handler.Handle(new DeleteTimesheetByIdCommand { Id = timesheet.Id }, default));

            Assert.Single(_uow.TimeSheets.As().Items);
            Assert.Single(_uow.ClassRoomTimeSheets.As().Items);
            Assert.Equal(0, _uow.Completed);
        }

        private sealed class User(Guid id) : ICurrentUserService
        {
            public Task<CurrentUser> GetAsync(CancellationToken cancellationToken = default) =>
                Task.FromResult(new CurrentUser(id, "user", "tenant", "u@x"));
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
