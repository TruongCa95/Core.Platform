namespace Modules.Approval.Contracts
{
    /// <summary>
    /// A safe summary of the business record taken at submit: a title and counts. Never money (pay, rates, KPI factors).
    /// </summary>
    /// <param name="Revision">Changes whenever the record changes; compared at approve time to refuse a stale approval.</param>
    public sealed record ApprovalSnapshot(string Title, IReadOnlyDictionary<string, int> Counts, string Revision);
}
