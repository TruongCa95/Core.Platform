namespace Modules.Organization.Contracts
{
    /// <summary>
    /// Who has taught where so far: the users named as class teacher, scheduled teacher or substitute, with the units
    /// of those classes. Used once per tenant to create the employee records of the existing teachers (HR extension,
    /// Phase 1). Organization declares the port; Timesheet, which owns sessions and schedules, implements it.
    /// </summary>
    public interface ITeachingHistorySource
    {
        Task<IReadOnlyList<TeachingHistoryEntry>> GetTeachingHistoryAsync(CancellationToken cancellationToken = default);
    }
}
