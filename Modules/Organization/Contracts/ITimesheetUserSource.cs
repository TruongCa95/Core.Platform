namespace Modules.Organization.Contracts
{
    /// <summary>
    /// Who may record and submit their own timesheets (the permission matrix decides it, not the job position). Used to
    /// warn when a teacher who can be scheduled could not confirm their sessions. Organization declares the port;
    /// Timesheet, which owns that permission, implements it.
    /// </summary>
    public interface ITimesheetUserSource
    {
        Task<IReadOnlySet<Guid>> GetUsersWhoRecordTimesheetsAsync(CancellationToken cancellationToken = default);
    }
}
