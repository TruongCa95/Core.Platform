namespace Modules.Approval.Contracts
{
    /// <summary>Where the app opens the business record: a route of the frontend's allow-list and a plain query. No confidential data.</summary>
    public sealed record ApprovalBusinessLink(string Route, string? Query = null);
}
