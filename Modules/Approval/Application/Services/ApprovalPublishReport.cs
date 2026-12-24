namespace Modules.Approval.Application.Services
{
    /// <summary>Errors stop publishing; warnings (a simulated sample with no eligible approver) must be acknowledged.</summary>
    public sealed record ApprovalPublishReport(IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings);
}
