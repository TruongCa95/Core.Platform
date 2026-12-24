using Domain.Enums;

namespace Modules.Approval.Contracts
{
    /// <summary>A unit involved in a business record and how the adapter found it.</summary>
    public sealed record ApprovalUnitRef(Guid OrgUnitId, ApprovalUnitSource Source);
}
