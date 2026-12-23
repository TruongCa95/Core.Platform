using BuildingBlocks.Authorization.Enforcement;

namespace Modules.Timesheet.Application.Services
{
    public interface ITimesheetLockGuard
    {
        /// <summary>
        /// Allows a create, update or delete of these sessions, or throws.
        /// <list type="number">
        /// <item>Units (HR extension): every session's class is in <paramref name="writeScope"/>, the caller's scope
        ///   for the write permission (null: no limit): <see cref="BuildingBlocks.Models.OperationNotAllowedException"/> (403).</item>
        /// <item>Ownership: a user changes only sessions they teach (as the substitute, or as the class's teacher when
        ///   there is no substitute), unless they hold TIMESHEET.VIEW_ALL tenant-wide or in the class's unit (403).</item>
        /// <item>Month closing, judged for the session's <b>owner</b>: a locked month, or one the owner submitted or got
        ///   finalized, cannot change (<see cref="TimesheetLockedException"/>), unless the caller holds
        ///   TIMESHEET.LOCKED_EDIT tenant-wide or in the class's unit.</item>
        /// </list>
        /// </summary>
        Task EnsureCanChangeAsync(IReadOnlyCollection<TimesheetSessionRef> sessions, CancellationToken cancellationToken = default,
            UnitScope? writeScope = null);
    }
}
