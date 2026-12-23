using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Classroom.Contracts;
using Modules.Timesheet.Application.Messages;
using Modules.Timesheet.Authorization;

namespace Modules.Timesheet.Application.Services
{
    /// <summary>
    /// Who may create, change or delete a timesheet session, and when (see <see cref="ITimesheetLockGuard"/>).
    /// A session belongs to the teacher who taught it: the recorded substitute, else the class's own teacher. Both the
    /// ownership and the month closing are judged for that owner, never for whoever happens to make the change, so one
    /// teacher can neither change another's sessions nor change them in a month the owner already handed in. A session
    /// belongs to the unit of its class: a role held in one unit reaches only that unit's sessions.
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

        public async Task EnsureCanChangeAsync(IReadOnlyCollection<TimesheetSessionRef> sessions, CancellationToken cancellationToken = default,
            UnitScope? writeScope = null)
        {
            if (sessions.Count == 0) return;

            var classIds = sessions.Select(s => s.ClassroomId).Where(id => id != Guid.Empty).Distinct().ToList();
            var classes = classIds.Count == 0
                ? new Dictionary<Guid, ClassroomSummary>()
                : (await _classrooms.GetByIdsAsync(classIds, cancellationToken)).ToDictionary(c => c.Id);
            Guid? OwnerOf(TimesheetSessionRef s) =>
                s.SubstituteTeacherId is Guid sub && sub != Guid.Empty ? sub
                : classes.TryGetValue(s.ClassroomId, out var c) && c.TeacherId is { } teacher && teacher != Guid.Empty ? teacher
                : null;
            Guid? CenterOf(TimesheetSessionRef s) => classes.TryGetValue(s.ClassroomId, out var c) ? c.OrgUnitId : null;

            // 0. Units: the write permission must reach the unit of every session's class.
            if (writeScope is { IsAll: false } && sessions.Any(s => !writeScope.Includes(CenterOf(s))))
                throw new OperationNotAllowedException(TimesheetMessages.SessionOutsideUnits);

            // 1. Ownership. Changing everyone's timesheets goes with seeing everyone's (TIMESHEET.VIEW_ALL), in the
            //    units where it is held.
            var viewAll = await _permissions.GetScopeAsync(TimesheetAuthorizationCatalog.ViewAll, cancellationToken);
            if (!viewAll.IsAll)
            {
                var me = (await _currentUser.GetAsync(cancellationToken)).UserId;
                if (sessions.Any(s => !viewAll.Includes(CenterOf(s)) && (me is null || OwnerOf(s) != me)))
                    throw new OperationNotAllowedException(TimesheetMessages.OnlyOwnSessions);
            }

            // 2. Month closing, for each owner. Editing locked or submitted months is a permission of its own.
            var lockedEdit = await _permissions.GetScopeAsync(TimesheetAuthorizationCatalog.LockedEdit, cancellationToken);
            if (lockedEdit.IsAll) return;
            var caller = (await _currentUser.GetAsync(cancellationToken)).UserId;
            var now = DateTime.UtcNow;
            var closingChecks = sessions.Where(s => !lockedEdit.Includes(CenterOf(s)))
                .Select(s => (s.Date.Year, s.Date.Month, Owner: OwnerOf(s))).Distinct();
            foreach (var (year, month, owner) in closingChecks)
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
                    var message = locked ? TimesheetMessages.MonthLocked
                        : mine ? TimesheetMessages.OwnMonthSubmitted
                        : TimesheetMessages.OwnerMonthSubmitted;
                    throw new TimesheetLockedException(string.Format(message, month, year));
                }
            }
        }
    }
}
