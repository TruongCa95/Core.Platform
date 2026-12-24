using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Contracts;
using Modules.Classroom.Contracts;
using Modules.Payroll.Contracts;

namespace Modules.Timesheet.Application.Services
{
    /// <summary>What Payroll asks of timesheets (the port is defined in Payroll.Contracts).</summary>
    public sealed class PayrollTimesheetSource : IPayrollTimesheetSource
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClassroomQueries _classrooms;
        private readonly IApprovalRequests? _approvals;

        public PayrollTimesheetSource(IUnitOfWork unitOfWork, IClassroomQueries classrooms, IApprovalRequests? approvals = null)
        {
            _unitOfWork = unitOfWork;
            _classrooms = classrooms;
            _approvals = approvals;
        }

        public async Task<IReadOnlyList<PayrollSession>> GetSessionsAsync(DateTime fromDate, DateTime toDate, Guid? teacherId = null, CancellationToken cancellationToken = default)
        {
            var rows = await (
                    from r in _unitOfWork.ClassRoomTimeSheets.GetAll()
                    where r.TimeSheetId != null && r.ClassRoomId != null
                    join ts in _unitOfWork.TimeSheets.GetAll() on r.TimeSheetId equals ts.Id
                    // Only sessions the teacher confirmed as taught are paid; unconfirmed ones ("chưa xác nhận") are not.
                    where ts.Date >= fromDate && ts.Date < toDate && ts.CompletedAt != null
                    select new { ts.Date, ClassroomId = r.ClassRoomId!.Value, r.NumberOfStudent, r.Level, r.TeacherId })
                .ToListAsync(cancellationToken);

            // Class details (code, allowance, level, own teacher) come from the Classroom module.
            var classes = (await _classrooms.GetByIdsAsync(rows.Select(r => r.ClassroomId).Distinct().ToList(), cancellationToken))
                .ToDictionary(c => c.Id);
            return rows
                .Where(r => classes.ContainsKey(r.ClassroomId))
                .Select(r =>
                {
                    var cls = classes[r.ClassroomId];
                    // A recorded substitute wins over the class's own teacher.
                    return new PayrollSession(r.Date, r.ClassroomId, cls.ClassCode, cls.Allowance, r.NumberOfStudent, r.Level ?? cls.Level, r.TeacherId ?? cls.TeacherId);
                })
                .Where(s => teacherId == null || s.TeacherId == teacherId)
                .ToList();
        }

        public async Task<IReadOnlyList<SessionTeacher>> GetSessionTeachersAsync(DateTime fromDate, DateTime toDate, CancellationToken cancellationToken = default)
        {
            var rows = await (
                    from r in _unitOfWork.ClassRoomTimeSheets.GetAll()
                    where r.TimeSheetId != null && r.ClassRoomId != null
                    join ts in _unitOfWork.TimeSheets.GetAll() on r.TimeSheetId equals ts.Id
                    where ts.Date >= fromDate && ts.Date < toDate
                    select new { ClassroomId = r.ClassRoomId!.Value, r.TeacherId })
                .Distinct()
                .ToListAsync(cancellationToken);

            var classes = (await _classrooms.GetByIdsAsync(rows.Select(r => r.ClassroomId).Distinct().ToList(), cancellationToken))
                .ToDictionary(c => c.Id);
            return rows
                .Select(r => (r.ClassroomId, Teacher: r.TeacherId ?? (classes.TryGetValue(r.ClassroomId, out var cls) ? cls.TeacherId : null)))
                .Where(r => r.Teacher != null)
                .Select(r => new SessionTeacher(r.ClassroomId, r.Teacher ?? Guid.Empty))
                .Distinct()
                .ToList();
        }

        public async Task<IReadOnlyDictionary<Guid, TimesheetSubmissionStatus>> GetClosingStatusesAsync(int year, int month, CancellationToken cancellationToken = default)
        {
            var rows = await _unitOfWork.TimesheetSubmissions.GetAll()
                .Where(s => s.Year == year && s.Month == month)
                .ToListAsync(cancellationToken);
            return rows.GroupBy(s => s.TeacherId).ToDictionary(g => g.Key, g => g.First().Status);
        }

        public async Task<IReadOnlySet<Guid>> GetApprovalHoldsAsync(int year, int month, CancellationToken cancellationToken = default)
        {
            if (_approvals == null) return new HashSet<Guid>();
            var held = await _approvals.GetHeldAsync(TimesheetMonthApprovalProcess.Type, year, month, cancellationToken);
            return held.Where(h => h.SubjectUserId.HasValue).Select(h => h.SubjectUserId!.Value).ToHashSet();
        }

        public async Task<IReadOnlyList<PayrollMonth>> GetLockedMonthsAsync(CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            var periods = await _unitOfWork.TimesheetPeriods.GetAll()
                .Where(p => p.LockAt != null && p.LockAt <= now)
                .Select(p => new PayrollMonth(p.Year, p.Month))
                .ToListAsync(cancellationToken);
            return periods.Distinct().OrderBy(m => m.Year).ThenBy(m => m.Month).ToList();
        }
    }
}
