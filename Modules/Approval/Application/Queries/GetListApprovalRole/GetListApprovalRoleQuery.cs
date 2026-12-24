using MediatR;

namespace Modules.Approval.Application.Queries.GetListApprovalRole
{
    /// <summary>The tenant's roles, for the level editor's role picker.</summary>
    public sealed class GetListApprovalRoleQuery : IRequest<IReadOnlyList<ApprovalRoleResult>>
    {
    }
}
