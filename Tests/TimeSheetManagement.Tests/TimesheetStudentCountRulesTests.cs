using Modules.Classroom.Contracts;
using Modules.Timesheet.Contracts;
using Xunit;
using static Modules.Timesheet.Application.Validators.TimesheetStudentCountRules;

namespace TimeSheetManagement.Tests
{
    public class TimesheetStudentCountRulesTests
    {
        private static readonly Guid ClassId = Guid.NewGuid();

        private static Dictionary<Guid, ClassInfo> Classes(int size) =>
            new() { [ClassId] = new ClassInfo("ITS1", size) };

        private static List<ClassroomDTO> Room(int students) =>
            new() { new ClassroomDTO { ClassroomId = ClassId, NumberOfStudent = students } };

        private static List<TimesheetReviewDTO> Rows(int count) =>
            Enumerable.Range(0, count).Select(_ => new TimesheetReviewDTO { StudentId = Guid.NewGuid() }).ToList();

        /// <summary>Everyone in <paramref name="rows"/> is an active student of the class.</summary>
        private static Dictionary<Guid, HashSet<Guid>> AllEnrolled(IEnumerable<TimesheetReviewDTO> rows) =>
            new() { [ClassId] = rows.Select(r => r.StudentId).ToHashSet() };

        private static List<(string Property, string Message)> Run(
            List<ClassroomDTO> rooms, List<TimesheetReviewDTO> rows, int classSize,
            Dictionary<Guid, HashSet<Guid>>? enrolled = null) =>
            Check(rooms, rows, Classes(classSize), enrolled ?? AllEnrolled(rows), new Dictionary<Guid, string>(), new HashSet<Guid>());

        [Fact]
        public void Valid_WhenRowsMatchAndFitTheClass()
        {
            var rows = Rows(3);
            Assert.Empty(Run(Room(3), rows, 5));
        }

        [Fact]
        public void Valid_WhenSessionHasAsManyStudentsAsTheClass()
        {
            var rows = Rows(5);
            Assert.Empty(Run(Room(5), rows, 5));
        }

        [Fact]
        public void Fails_WhenRowsDifferFromNumberOfStudents()
        {
            var rows = Rows(3);
            Assert.Contains(Run(Room(4), rows, 5), f => f.Message.Contains("must equal the number of student rows"));
        }

        [Fact]
        public void Fails_WhenMoreStudentsThanTheClassHas()
        {
            var rows = Rows(6);
            Assert.Contains(Run(Room(6), rows, 5), f => f.Message.Contains("ITS1") && f.Message.Contains("5"));
        }

        [Fact]
        public void Fails_WhenARowHasNoStudent()
        {
            var rows = Rows(2);
            rows.Add(new TimesheetReviewDTO { StudentId = Guid.Empty });
            Assert.Contains(Run(Room(3), rows, 5), f => f.Message.Contains("must have a student selected"));
        }

        [Fact]
        public void Fails_WhenAStudentRepeats()
        {
            var rows = Rows(2);
            rows.Add(new TimesheetReviewDTO { StudentId = rows[0].StudentId });
            Assert.Contains(Run(Room(3), rows, 5), f => f.Message.Contains("more than once"));
        }

        [Fact]
        public void Fails_WhenClassroomIsUnknown()
        {
            var rows = Rows(1);
            var failures = Check(Room(1), rows, new Dictionary<Guid, ClassInfo>(), AllEnrolled(rows), new Dictionary<Guid, string>(), new HashSet<Guid>());
            Assert.Contains(failures, f => f.Message == "Classroom not found.");
        }

        [Fact]
        public void Skipped_WhenNoClassroomsAreSent()
        {
            var rows = Rows(2);
            Assert.Empty(Check(new List<ClassroomDTO>(), rows, Classes(5), AllEnrolled(rows), new Dictionary<Guid, string>(), new HashSet<Guid>()));
        }

        [Fact]
        public void Fails_WhenAStudentDoesNotBelongToTheClass()
        {
            var rows = Rows(3);
            var outsider = rows[1].StudentId;
            var enrolled = new Dictionary<Guid, HashSet<Guid>>
            {
                [ClassId] = rows.Where(r => r.StudentId != outsider).Select(r => r.StudentId).ToHashSet()
            };
            var names = new Dictionary<Guid, string> { [outsider] = "Nguyen Van A" };

            var failures = Check(Room(3), rows, Classes(5), enrolled, names, new HashSet<Guid>());

            var f = Assert.Single(failures);
            Assert.Contains("Nguyen Van A", f.Message);
            Assert.Contains("ITS1", f.Message);
        }

        [Fact]
        public void Fails_WhenTheClassHasNoActiveStudents()
        {
            var rows = Rows(2);
            var failures = Check(Room(2), rows, Classes(5), new Dictionary<Guid, HashSet<Guid>>(), new Dictionary<Guid, string>(), new HashSet<Guid>());
            Assert.Equal(2, failures.Count(f => f.Message.Contains("does not belong to class")));
        }

        [Fact]
        public void Fails_WhenAStudentIsNoLongerStudying()
        {
            var rows = Rows(3);
            var left = rows[2].StudentId;
            var names = new Dictionary<Guid, string> { [left] = "Tran Thi B" };

            var failures = Check(Room(3), rows, Classes(5), AllEnrolled(rows), names, new HashSet<Guid> { left });

            // Reported once as "no longer studying", not also as "not in the class".
            var f = Assert.Single(failures);
            Assert.Contains("Tran Thi B", f.Message);
            Assert.Contains("no longer studying", f.Message);
        }

        [Fact]
        public void Valid_WhenOtherStudentsAreInactiveButNotSelected()
        {
            var rows = Rows(2);
            var failures = Check(Room(2), rows, Classes(5), AllEnrolled(rows),
                new Dictionary<Guid, string>(), new HashSet<Guid> { Guid.NewGuid() });
            Assert.Empty(failures);
        }
    }
}
