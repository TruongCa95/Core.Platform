using MediatR;

namespace Modules.Approval.Application.Queries.GetApprovalVersion
{
    public sealed class GetApprovalVersionQuery : IRequest<GetApprovalVersionQueryResult>
    {
        public Guid DefinitionId { get; set; }

        public Guid VersionId { get; set; }
    }
}
