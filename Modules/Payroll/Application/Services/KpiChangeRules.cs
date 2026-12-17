using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Classroom.Contracts;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Services
{
    /// <summary>
    /// When a class's KPI for a month may still change (checked when it is requested and again when it is approved):
    /// the class is active, and the month is not closed for it: not locked in Chốt công, and no teacher of the class
    /// (its own teacher, or whoever taught it that month) has had the month finalized or the month's pay approved.
    /// </summary>
    public static class KpiChangeRules
    {
        public const string ClosedMessage = "Tháng {0}/{1} của lớp {2} đã chốt công, không thể cập nhật lại KPI.";

        /// <summary>Who taught which class and what is closed in the month, for the KPI screen and for the checks below.</summary>
        public static async Task<KpiMonthInfoDTO> GetMonthInfoAsync(
            int year, int month, IPayrollTimesheetSource timesheets, IUnitOfWork unitOfWork, CancellationToken cancellationToken)
        {
            var from = new DateTime(year, month, 1);
            var taught = await timesheets.GetSessionTeachersAsync(from, from.AddMonths(1), cancellationToken);
            var locks = new KpiMonthInfoDTO
            {
                Year = year,
                Month = month,
                TeachersByClassroom = taught.GroupBy(t => t.ClassroomId).ToDictionary(g => g.Key, g => g.Select(t => t.TeacherId).Distinct().ToList()),
            };
            var lockedMonths = await timesheets.GetLockedMonthsAsync(cancellationToken);
            locks.MonthLocked = lockedMonths.Contains(new PayrollMonth(year, month));

            var finalized = (await timesheets.GetClosingStatusesAsync(year, month, cancellationToken))
                .Where(s => s.Value == TimesheetSubmissionStatus.Finalized)
                .Select(s => s.Key);
            var approved = await unitOfWork.PayrollPayments.GetAll()
                .Where(p => p.IsActive && p.Year == year && p.Month == month)
                .Select(p => p.TeacherId)
                .ToListAsync(cancellationToken);
            var closed = finalized.Concat(approved).ToHashSet();
            locks.ClosedTeacherIds = closed.ToList();

            locks.LockedClassroomIds = taught.Where(t => closed.Contains(t.TeacherId)).Select(t => t.ClassroomId).Distinct().ToList();
            return locks;
        }

        public static bool IsLocked(KpiMonthInfoDTO locks, Guid classroomId, Guid? classTeacherId) =>
            locks.MonthLocked
            || locks.LockedClassroomIds.Contains(classroomId)
            || (classTeacherId is Guid t && locks.ClosedTeacherIds.Contains(t));

        public static async Task<ClassroomSummary> EnsureCanChangeAsync(
            Guid classroomId, int year, int month,
            IClassroomQueries classrooms, IPayrollTimesheetSource timesheets, IUnitOfWork unitOfWork,
            CancellationToken cancellationToken)
        {
            var classroom = await classrooms.FindAsync(classroomId, cancellationToken)
                            ?? throw new KeyNotFoundException("Không tìm thấy lớp học.");
            if (classroom.IsDeleted || classroom.Status != ClassRoomStatusEnums.Active)
            {
                throw new ArgumentException("Chỉ được đánh giá KPI cho các lớp học có trạng thái Hoạt động.");
            }

            var locks = await GetMonthInfoAsync(year, month, timesheets, unitOfWork, cancellationToken);
            if (IsLocked(locks, classroomId, classroom.TeacherId))
            {
                throw new ArgumentException(string.Format(ClosedMessage, month, year, classroom.ClassCode));
            }
            return classroom;
        }
    }
}
