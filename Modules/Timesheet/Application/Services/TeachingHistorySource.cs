using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Classroom.Contracts;
using Modules.Organization.Contracts;

namespace Modules.Timesheet.Application.Services
{
    /// <summary>
    /// Who has taught where (the port is in Organization.Contracts): class teachers, scheduled teachers and the teacher
    /// of each session (the substitute, else the class teacher), with the class's unit and the first day.
    /// </summary>
    public sealed class TeachingHistorySource : ITeachingHistorySource
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClassroomQueries _classrooms;

        public TeachingHistorySource(IUnitOfWork unitOfWork, IClassroomQueries classrooms)
        {
            _unitOfWork = unitOfWork;
            _classrooms = classrooms;
        }

        public async Task<IReadOnlyList<TeachingHistoryEntry>> GetTeachingHistoryAsync(CancellationToken cancellationToken = default)
        {
            var classes = (await _classrooms.GetAllAsync(cancellationToken)).ToDictionary(c => c.Id);

            var sessions = await _unitOfWork.ClassRoomTimeSheets.GetAll()
                .Where(l => l.ClassRoomId != null && l.TimeSheetId != null)
                .Join(_unitOfWork.TimeSheets.GetAll(), l => l.TimeSheetId, t => t.Id, (l, t) => new { l.ClassRoomId, l.TeacherId, t.Date })
                .GroupBy(x => new { x.ClassRoomId, x.TeacherId })
                .Select(g => new { g.Key.ClassRoomId, g.Key.TeacherId, First = g.Min(x => x.Date) })
                .ToListAsync(cancellationToken);
            var schedules = await _unitOfWork.TimeSheetSchedules.GetAll()
                .Where(s => s.IsActive)
                .GroupBy(s => new { s.ClassroomId, s.TeacherId })
                .Select(g => new { g.Key.ClassroomId, g.Key.TeacherId, First = g.Min(s => s.ScheduledDate) })
                .ToListAsync(cancellationToken);

            var entries = new List<TeachingHistoryEntry>();
            foreach (var c in classes.Values.Where(c => c.TeacherId.HasValue))
                entries.Add(new TeachingHistoryEntry(c.TeacherId.GetValueOrDefault(), c.OrgUnitId, null, c.CreatedDate));
            foreach (var s in sessions)
            {
                if (s.ClassRoomId is not { } classId || !classes.TryGetValue(classId, out var c)) continue;
                var teacher = s.TeacherId ?? c.TeacherId;
                if (teacher.HasValue) entries.Add(new TeachingHistoryEntry(teacher.Value, c.OrgUnitId, s.First.Date, c.CreatedDate));
            }
            foreach (var s in schedules)
            {
                if (!classes.TryGetValue(s.ClassroomId, out var c)) continue;
                entries.Add(new TeachingHistoryEntry(s.TeacherId, c.OrgUnitId, s.First.Date, c.CreatedDate));
            }
            return entries;
        }
    }
}
