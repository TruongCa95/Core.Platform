using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Classroom.Contracts;
using Modules.Timesheet.Authorization;

namespace Modules.Timesheet.Application.Services
{
    /// <summary>
    /// Who may create, change or delete a timesheet session, and when (see <see cref="ITimesheetLockGuard"/>).
    /// A session belongs to the teacher who taught it: the recorded substitute, else the class's own teacher. Both the
    /// ownership and the month closing are judged for that owner, never for whoever happens to make the change, so one
    /// teacher can neither change another's sessions nor change them in a month the owner already handed in.
    /// </summary>
    public sealed class TimesheetLockGuard : ITimesheetLockGuard
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IPermissionService _permissions;
        private readonly IClassroomQueries _classrooms;

        public TimesheetLockGuard(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IPermissionService permissions, IClassroomQueries classrooms)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _permissions = permissions;
            _classrooms = classrooms;
        }

        public async Task EnsureCanChangeAsync(IReadOnlyCollection<TimesheetSessionRef> sessions, CancellationToken cancellationToken = default)
        {
            if (sessions.Count == 0) return;

            var classIds = sessions.Select(s => s.ClassroomId).Where(id => id != Guid.Empty).Distinct().ToList();
            var classTeachers = classIds.Count == 0
                ? new Dictionary<Guid, Guid?>()
                : (await _classrooms.GetByIdsAsync(classIds, cancellationToken)).ToDictionary(c => c.Id, c => c.TeacherId);
            Guid? OwnerOf(TimesheetSessionRef s) =>
                s.SubstituteTeacherId is Guid sub && sub != Guid.Empty ? sub
                : classTeachers.TryGetValue(s.ClassroomId, out var teacher) && teacher != Guid.Empty ? teacher
                : null;

            // 1. Ownership. Changing everyone's timesheets goes with seeing everyone's (TIMESHEET.VIEW_ALL).
            if (!await _permissions.HasAsync(TimesheetAuthorizationCatalog.ViewAll, cancellationToken))
            {
                var user = await _currentUser.GetAsync(cancellationToken);
                if (user.UserId is not Guid me || sessions.Any(s => OwnerOf(s) != me))
                {
                    throw new OperationNotAllowedException(
                        "Bạn chỉ được thêm, sửa hoặc xóa buổi dạy của chính mình (buổi bạn dạy, kể cả dạy thay).");
                }
            }

            // 2. Month closing, for each owner. Editing locked or submitted months is a permission of its own.
            if (await _permissions.HasAsync(TimesheetAuthorizationCatalog.LockedEdit, cancellationToken)) return;
            var caller = (await _currentUser.GetAsync(cancellationToken)).UserId;
            var now = DateTime.UtcNow;
            foreach (var (year, month, owner) in sessions.Select(s => (s.Date.Year, s.Date.Month, OwnerOf(s))).Distinct())
            {
                var period = await _unitOfWork.TimesheetPeriods.GetAll()
                    .FirstOrDefaultAsync(p => p.Year == year && p.Month == month, cancellationToken);
                var locked = period?.IsLocked(now) == true;

                // A month the owner already submitted (or that was finalized for them) is closed even before its closing date.
                var status = owner is Guid teacherId
                    ? (await _unitOfWork.TimesheetSubmissions.GetAll()
                        .FirstOrDefaultAsync(s => s.TeacherId == teacherId && s.Year == year && s.Month == month, cancellationToken))?.Status
                    : null;

                if (!TimesheetLockRules.CanEdit(false, locked, status))
                {
                    var mine = owner is not null && owner == caller;
                    throw new TimesheetLockedException(
                        locked
                            ? $"Timesheet tháng {month}/{year} đã bị khóa, bạn không thể chỉnh sửa. Hãy liên hệ admin nếu cần thay đổi."
                            : mine
                                ? $"Bạn đã submit timesheet tháng {month}/{year} nên không chỉnh sửa được nữa. Hãy liên hệ admin để mở lại nếu cần thay đổi."
                                : $"Giáo viên của buổi dạy đã submit timesheet tháng {month}/{year} nên không chỉnh sửa được nữa. Hãy mở lại tháng cho giáo viên trước nếu cần thay đổi.");
                }
            }
        }
    }
}
