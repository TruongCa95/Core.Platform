using System.Security.Cryptography;
using System.Text;
using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Contracts;
using Modules.Classroom.Contracts;
using Modules.Organization.Contracts;

namespace Modules.Timesheet.Application.Services
{

    /// <summary>
    /// Reads of a teacher's month that approval needs (D16): the sessions the teacher owns, the units involved (never taken from
    /// the client) and the revision token of the sessions.
    /// </summary>
    public sealed class TimesheetApprovalUnits
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClassroomQueries _classrooms;
        private readonly IEmployeeAssignmentSource _assignments;

        public TimesheetApprovalUnits(IUnitOfWork unitOfWork, IClassroomQueries classrooms, IEmployeeAssignmentSource assignments)
        {
            _unitOfWork = unitOfWork;
            _classrooms = classrooms;
            _assignments = assignments;
        }

        public static (DateTime From, DateTime To) MonthRange(int year, int month)
        {
            var from = new DateTime(year, month, 1);
            return (from, from.AddMonths(1));
        }

        public async Task<IReadOnlyList<TimesheetMonthSession>> GetSessionsAsync(Guid teacherId, int year, int month, CancellationToken cancellationToken)
        {
            var (start, end) = MonthRange(year, month);
            var ownClasses = (await _classrooms.GetIdsOfTeacherAsync(teacherId, cancellationToken)).ToList();
            var rows = await (
                    from r in _unitOfWork.ClassRoomTimeSheets.GetAll()
                    where r.TimeSheetId != null && r.ClassRoomId != null
                        && (r.TeacherId == teacherId || (r.TeacherId == null && ownClasses.Contains(r.ClassRoomId.Value)))
                    join ts in _unitOfWork.TimeSheets.GetAll() on r.TimeSheetId equals ts.Id
                    where ts.Date >= start && ts.Date < end
                    select new { LinkId = r.Id, TimeSheetId = ts.Id, ClassId = r.ClassRoomId!.Value, ts.CompletedAt, LinkUpdated = r.UpdatedDate, SessionUpdated = ts.UpdatedDate })
                .ToListAsync(cancellationToken);
            return rows.Select(r => new TimesheetMonthSession(r.LinkId, r.TimeSheetId, r.ClassId, r.CompletedAt != null, r.LinkUpdated, r.SessionUpdated, r.CompletedAt)).ToList();
        }

        /// <summary>Changes whenever a session of the month is added, removed, edited or (un)confirmed.</summary>
        public static string Revision(IReadOnlyCollection<TimesheetMonthSession> sessions)
        {
            var text = string.Join(';', sessions.OrderBy(s => s.LinkId)
                .Select(s => $"{s.LinkId:N}|{s.TimeSheetId:N}|{s.LinkUpdated.Ticks}|{s.SessionUpdated.Ticks}|{s.CompletedAt?.Ticks ?? 0}"));
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..32];
        }

        /// <summary>
        /// D16: the units of the classes of the confirmed sessions; else the one unit the teacher is assigned to in the month; else none
        /// (a manager with TASK_MANAGE sets them by hand and the first level waits).
        /// </summary>
        public async Task<IReadOnlyList<ApprovalUnitRef>> ResolveAsync(Guid teacherId, int year, int month, IReadOnlyCollection<TimesheetMonthSession>? sessions,
            CancellationToken cancellationToken)
        {
            sessions ??= await GetSessionsAsync(teacherId, year, month, cancellationToken);
            var classIds = sessions.Where(s => s.Confirmed).Select(s => s.ClassroomId).Distinct().ToList();
            if (classIds.Count > 0)
            {
                var units = (await _classrooms.GetByIdsAsync(classIds, cancellationToken))
                    .Where(c => c.OrgUnitId.HasValue).Select(c => c.OrgUnitId!.Value).Distinct().ToList();
                if (units.Count > 0) return units.Select(u => new ApprovalUnitRef(u, ApprovalUnitSource.Sessions)).ToList();
            }

            var employee = await _assignments.FindByUserAsync(teacherId, cancellationToken);
            if (employee == null) return Array.Empty<ApprovalUnitRef>();
            var (start, end) = MonthRange(year, month);
            var assigned = (await _assignments.GetAssignmentsAsync(new[] { employee.Id }, start, end.AddDays(-1), cancellationToken))
                .Select(a => a.OrgUnitId).Distinct().ToList();
            // Several assignments and no confirmed session: it is not for the code to guess which one.
            return assigned.Count == 1 ? new[] { new ApprovalUnitRef(assigned[0], ApprovalUnitSource.Assignment) } : Array.Empty<ApprovalUnitRef>();
        }
    }
}
