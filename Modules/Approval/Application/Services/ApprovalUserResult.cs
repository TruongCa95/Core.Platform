namespace Modules.Approval.Application.Services
{
    /// <summary>A person in a picker or a history line.</summary>
    public sealed record ApprovalUserResult(Guid Id, string DisplayName, string Username);
}
