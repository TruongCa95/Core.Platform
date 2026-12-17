namespace Modules.Timesheet.Application.Services
{
    public interface ITimesheetLockGuard
    {
        /// <summary>
        /// Allows a create, update or delete of these sessions, or throws.
        /// <list type="number">
        /// <item>Ownership: without TIMESHEET.VIEW_ALL a user changes only sessions they teach (as the substitute, or as
        ///   the class's teacher when there is no substitute): <see cref="BuildingBlocks.Models.OperationNotAllowedException"/> (403).</item>
        /// <item>Month closing, judged for the session's <b>owner</b>: a locked month, or one the owner submitted or got
        ///   finalized, cannot change (<see cref="TimesheetLockedException"/>), unless the caller holds TIMESHEET.LOCKED_EDIT.</item>
        /// </list>
        /// </summary>
        Task EnsureCanChangeAsync(IReadOnlyCollection<TimesheetSessionRef> sessions, CancellationToken cancellationToken = default);
    }
}
