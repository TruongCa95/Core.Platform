namespace Modules.Approval.Application.Services
{
    /// <summary>A user left out of a level's candidates and the reason code.</summary>
    public sealed record ApprovalExclusion(Guid UserId, string Reason);
}
