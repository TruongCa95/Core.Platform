using MediatR;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Queries.GetListApprovalEligibleUser
{
    /// <summary>Users who hold APPROVAL.TASK_ACT in the unit (tenant-wide holders included), or tenant-wide only when no unit is given. Administrators are not listed.</summary>
    public sealed class GetListApprovalEligibleUserQuery : IRequest<IReadOnlyList<ApprovalUserResult>>
    {
        public Guid? OrgUnitId { get; set; }
    }
}
