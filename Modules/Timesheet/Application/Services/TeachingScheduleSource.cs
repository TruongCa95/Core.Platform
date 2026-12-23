using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Classroom.Contracts;
using Modules.WorkSchedule.Contracts;

namespace Modules.Timesheet.Application.Services
{
    /// <summary>The teaching sessions of some teachers in a period (the port is in WorkSchedule.Contracts). Read only.</summary>
    public sealed class TeachingScheduleSource : ITeachingScheduleSource
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClassroomQueries _classrooms;

        public TeachingScheduleSource(IUnitOfWork unitOfWork, IClassroomQueries classrooms)
        {
            _unitOfWork = unitOfWork;
            _classrooms = classrooms;
        }

        public async Task<IReadOnlyList<TeachingSession>> GetSessionsAsync(
            IReadOnlyCollection<Guid> teacherUserIds, DateTime from, DateTime to, CancellationToken cancellationToken = default)
        {
            if (teacherUserIds.Count == 0) return Array.Empty<TeachingSession>();
            var teachers = teacherUserIds.Distinct().ToList();
            var first = from.Date;
            var endExclusive = to.Date.AddDays(1);
            var rows = await _unitOfWork.TimeSheetSchedules.GetAll()
                .Where(s => s.IsActive && teachers.Contains(s.TeacherId) && s.ScheduledDate >= first && s.ScheduledDate < endExclusive)
                .Select(s => new { s.Id, s.TeacherId, s.ScheduledDate, s.StartTime, s.EndTime, s.ClassroomId })
                .ToListAsync(cancellationToken);
            var names = (await _classrooms.GetByIdsAsync(rows.Select(r => r.ClassroomId).Distinct().ToList(), cancellationToken))
                .ToDictionary(c => c.Id, c => c.ClassName);
            return rows
                .Select(r => new TeachingSession(r.Id, r.TeacherId, r.ScheduledDate.Date, r.StartTime, r.EndTime, r.ClassroomId,
                    names.TryGetValue(r.ClassroomId, out var name) ? name : string.Empty))
                .ToList();
        }
    }
}
