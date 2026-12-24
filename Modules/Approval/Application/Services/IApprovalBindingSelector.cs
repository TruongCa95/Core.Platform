namespace Modules.Approval.Application.Services
{
    /// <summary>
    /// Picks the published binding of a request (doc 02 §3.1): exactly one involved unit with its own published definition
    /// uses it; otherwise (several units, none, or no override) the tenant default. Null when nothing is published.
    /// </summary>
    public interface IApprovalBindingSelector
    {
        Task<ApprovalBinding?> SelectAsync(string processType, IReadOnlyCollection<Guid> orgUnitIds, CancellationToken cancellationToken = default);

        /// <summary>The published binding of exactly this scope (tenant default or one unit), or null.</summary>
        Task<ApprovalBinding?> FindPublishedAsync(string processType, Guid? orgUnitId, CancellationToken cancellationToken = default);
    }
}
