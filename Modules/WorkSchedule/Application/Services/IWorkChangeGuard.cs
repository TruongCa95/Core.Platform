namespace Modules.WorkSchedule.Application.Services
{
    /// <summary>
    /// When a session may still be changed (D2-8, plan 5.5): a session whose day has passed needs the permission to edit
    /// the past and a reason; a session whose attendance is closed cannot be changed at all (409).
    /// </summary>
    public interface IWorkChangeGuard
    {
        /// <exception cref="BuildingBlocks.Models.OperationNotAllowedException">The day has passed and the caller may not edit the past there (403).</exception>
        /// <exception cref="ArgumentException">The day has passed and no reason was given (400).</exception>
        /// <exception cref="System.Data.DuplicateNameException">A session is closed for attendance (409).</exception>
        Task EnsureCanChangeAsync(IEnumerable<WorkOccurrence> sessions, string? reason, CancellationToken cancellationToken = default);

        /// <summary>The same check for the sessions of one rule from <paramref name="fromDay"/> up to yesterday (nothing to check if that is in the future).</summary>
        Task EnsureCanChangeRulePastAsync(Guid ruleId, DateTime fromDay, string? reason, CancellationToken cancellationToken = default);
    }
}
