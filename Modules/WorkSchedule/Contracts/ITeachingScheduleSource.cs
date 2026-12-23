namespace Modules.WorkSchedule.Contracts
{
    /// <summary>
    /// The teaching sessions of some teachers in a period, so a work shift that overlaps one can be flagged. The work
    /// schedule declares the port; Timesheet, which owns the teaching schedule, implements it. Read only.
    /// </summary>
    public interface ITeachingScheduleSource
    {
        /// <summary>Active teaching sessions of the given teachers (login ids) from <paramref name="from"/> to <paramref name="to"/>, both days included.</summary>
        Task<IReadOnlyList<TeachingSession>> GetSessionsAsync(
            IReadOnlyCollection<Guid> teacherUserIds, DateTime from, DateTime to, CancellationToken cancellationToken = default);
    }
}
