using MediatR;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Queries.GetListApprovalAssignee
{
    /// <summary>People who could be assigned the open task of a request: eligible in every unit of its scope and not excluded by separation of duties.</summary>
    public sealed class GetListApprovalAssigneeQuery : IRequest<IReadOnlyList<ApprovalUserResult>>
    {
        public Guid InstanceId { get; set; }
    }
}
