using BuildingBlocks.Helpers;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Contracts;
using Modules.WorkSchedule.Contracts;

namespace Modules.WorkSchedule.Application.Services
{
    /// <inheritdoc />
    public sealed class WorkConflictFinder : IWorkConflictFinder
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmployeeAssignmentSource _employees;
        private readonly ITeachingScheduleSource _teaching;

        public WorkConflictFinder(IUnitOfWork unitOfWork, IEmployeeAssignmentSource employees, ITeachingScheduleSource teaching)
        {
            _unitOfWork = unitOfWork;
            _employees = employees;
            _teaching = teaching;
        }

        public async Task<IReadOnlyList<WorkConflict>> FindAsync(IReadOnlyList<WorkOccurrence> sessions, bool includeReviewed = false,
            CancellationToken cancellationToken = default)
        {
            var planned = sessions.Where(s => !s.IsCancelled).ToList();
            if (planned.Count == 0) return Array.Empty<WorkConflict>();

            var people = await _employees.GetEmployeesAsync(planned.Select(s => s.EmployeeId).Distinct().ToList(), cancellationToken);
            var loginOf = people.Where(p => p.UserId.HasValue).ToDictionary(p => p.Id, p => p.UserId!.Value);
            if (loginOf.Count == 0) return Array.Empty<WorkConflict>();

            var from = planned.Min(s => s.WorkDate).AddDays(-1);
            var to = planned.Max(s => s.WorkDate).AddDays(1);
            var teaching = await _teaching.GetSessionsAsync(loginOf.Values.Distinct().ToList(), from, to, cancellationToken);
            if (teaching.Count == 0) return Array.Empty<WorkConflict>();
            var byTeacher = teaching.ToLookup(t => t.TeacherUserId);

            var conflicts = new List<WorkConflict>();
            foreach (var work in planned.Where(s => loginOf.ContainsKey(s.EmployeeId)))
            {
                foreach (var lesson in byTeacher[loginOf[work.EmployeeId]])
                {
                    var (lessonStart, lessonEnd) = LessonMoments(lesson);
                    var start = work.StartUtc > lessonStart ? work.StartUtc : lessonStart;
                    var end = work.EndUtc < lessonEnd ? work.EndUtc : lessonEnd;
                    if (start < end) conflicts.Add(new WorkConflict(work, lesson, start, end));
                }
            }
            if (conflicts.Count == 0 || includeReviewed) return conflicts;

            var keys = conflicts.Select(c => c.Work.SourceKey).Distinct().ToList();
            var reviewed = (await _unitOfWork.WorkConflictReviews.GetAll().Where(r => keys.Contains(r.WorkSourceKey))
                    .Select(r => new { r.WorkSourceKey, r.TeachingScheduleId }).ToListAsync(cancellationToken))
                .Select(r => (r.WorkSourceKey, r.TeachingScheduleId)).ToHashSet();
            return conflicts.Where(c => !reviewed.Contains((c.Work.SourceKey, c.Teaching.Id))).ToList();
        }

        /// <summary>Teaching sessions are scheduled in Vietnam time; an end at or before the start ends the next day.</summary>
        private static (DateTime Start, DateTime End) LessonMoments(TeachingSession lesson)
        {
            var startLocal = DateTime.SpecifyKind(lesson.Date.Date + lesson.StartTime, DateTimeKind.Unspecified);
            var endLocal = DateTime.SpecifyKind(lesson.Date.Date + lesson.EndTime, DateTimeKind.Unspecified);
            if (endLocal <= startLocal) endLocal = endLocal.AddDays(1);
            return (TimeZoneInfo.ConvertTimeToUtc(startLocal, VietnamTime.Zone), TimeZoneInfo.ConvertTimeToUtc(endLocal, VietnamTime.Zone));
        }
    }
}
