using Domain.Repositories;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Modules.Classroom.Contracts;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Validators
{
    /// <summary>
    /// Student-count consistency shared by create and update:
    /// the number of students of the session must equal the number of student rows (reviews),
    /// every row needs a distinct student, and the session cannot have more students than the class
    /// has in classroom management.
    /// </summary>
    public static class TimesheetStudentCountRules
    {
        /// <summary>A class as stored in classroom management.</summary>
        public sealed record ClassInfo(string ClassCode, int NumberOfStudent);

        /// <summary>
        /// Pure rule check. Returns (property, message) pairs; empty when valid.
        /// <paramref name="enrolledByClass"/> maps a class id to the ids of its active students;
        /// <paramref name="studentNames"/> is only used to word the messages.
        /// </summary>
        public static List<(string Property, string Message)> Check(
            IReadOnlyList<ClassroomDTO> rooms,
            IReadOnlyList<TimesheetReviewDTO> rows,
            IReadOnlyDictionary<Guid, ClassInfo> classes,
            IReadOnlyDictionary<Guid, HashSet<Guid>> enrolledByClass,
            IReadOnlyDictionary<Guid, string> studentNames,
            IReadOnlySet<Guid> inactiveStudentIds)
        {
            var failures = new List<(string, string)>();

            // Update without classrooms keeps the existing links, so there is no count to compare.
            if (rooms.Count == 0) return failures;

            foreach (var room in rooms)
            {
                if (room.NumberOfStudent < 1)
                {
                    failures.Add(("Classrooms", "Number of students must be at least 1."));
                }
            }

            if (rows.Any(r => r.StudentId == Guid.Empty))
            {
                failures.Add(("TimesheetReviews", "Every student row must have a student selected."));
            }

            var selected = rows.Where(r => r.StudentId != Guid.Empty).Select(r => r.StudentId).ToList();
            if (selected.Count != selected.Distinct().Count())
            {
                failures.Add(("TimesheetReviews", "A student appears more than once in the reviews."));
            }

            var expected = rooms.Sum(r => r.NumberOfStudent);
            if (selected.Count != expected)
            {
                failures.Add((
                    "TimesheetReviews",
                    $"Number of students ({expected}) must equal the number of student rows ({selected.Count})."));
            }

            foreach (var room in rooms)
            {
                if (!classes.TryGetValue(room.ClassroomId, out var cls))
                {
                    failures.Add(("Classrooms", "Classroom not found."));
                }
                else if (room.NumberOfStudent > cls.NumberOfStudent)
                {
                    failures.Add((
                        "Classrooms",
                        $"Class {cls.ClassCode} has {cls.NumberOfStudent} student(s) in classroom management; " +
                        $"a session cannot have {room.NumberOfStudent}."));
                }
            }

            // Every selected student must be an active student of (one of) the session's classes.
            var classCodes = string.Join(", ", rooms
                .Select(r => classes.TryGetValue(r.ClassroomId, out var c) ? c.ClassCode : null)
                .Where(code => code != null)
                .Distinct());
            foreach (var studentId in selected.Distinct())
            {
                string NameOf() => studentNames.TryGetValue(studentId, out var n) ? n : studentId.ToString();

                // A student who left (deactivated) cannot be in a session; no need to also report the class.
                if (inactiveStudentIds.Contains(studentId))
                {
                    failures.Add(("TimesheetReviews", $"Student '{NameOf()}' is no longer studying."));
                    continue;
                }

                var belongs = rooms.Any(r =>
                    enrolledByClass.TryGetValue(r.ClassroomId, out var members) && members.Contains(studentId));
                if (!belongs)
                {
                    failures.Add((
                        "TimesheetReviews",
                        $"Student '{NameOf()}' does not belong to class {classCodes}."));
                }
            }

            return failures;
        }

        public static void Apply<T>(
            AbstractValidator<T> validator,
            IUnitOfWork unitOfWork,
            Func<T, List<ClassroomDTO>?> classrooms,
            Func<T, List<TimesheetReviewDTO>?> reviews)
        {
            validator.RuleFor(x => x).CustomAsync(async (command, context, cancellationToken) =>
            {
                var rooms = classrooms(command) ?? new List<ClassroomDTO>();
                var rows = reviews(command) ?? new List<TimesheetReviewDTO>();
                if (rooms.Count == 0) return;

                var ids = rooms.Select(r => r.ClassroomId).Distinct().ToList();
                var classes = (await unitOfWork.Classrooms.GetAll()
                        .Where(c => ids.Contains(c.Id))
                        .Select(c => new { c.Id, c.ClassCode, c.NumberOfStudent })
                        .ToListAsync(cancellationToken))
                    .ToDictionary(c => c.Id, c => new ClassInfo(c.ClassCode, c.NumberOfStudent));

                var selectedIds = rows.Select(r => r.StudentId).Where(id => id != Guid.Empty).Distinct().ToList();
                var enrolments = await unitOfWork.StudentClasses.GetAll()
                    .Where(sc => sc.IsActive && ids.Contains(sc.ClassId) && selectedIds.Contains(sc.StudentId))
                    .Select(sc => new { sc.ClassId, sc.StudentId })
                    .ToListAsync(cancellationToken);
                var enrolledByClass = enrolments
                    .GroupBy(e => e.ClassId)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.StudentId).ToHashSet());
                var students = await unitOfWork.Students.GetAll()
                    .Where(s => selectedIds.Contains(s.Id))
                    .Select(s => new { s.Id, s.Name, s.IsActive })
                    .ToListAsync(cancellationToken);
                var studentNames = students.ToDictionary(s => s.Id, s => s.Name);
                var inactiveStudentIds = students.Where(s => !s.IsActive).Select(s => s.Id).ToHashSet();

                foreach (var (property, message) in Check(rooms, rows, classes, enrolledByClass, studentNames, inactiveStudentIds))
                {
                    context.AddFailure(property, message);
                }
            });
        }
    }
}
