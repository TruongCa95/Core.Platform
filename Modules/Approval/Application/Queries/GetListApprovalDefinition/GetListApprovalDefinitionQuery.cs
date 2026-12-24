using MediatR;

namespace Modules.Approval.Application.Queries.GetListApprovalDefinition
{
    /// <summary>The registered processes and the definitions of the tenant (optionally of one process), with their versions.</summary>
    public sealed class GetListApprovalDefinitionQuery : IRequest<GetListApprovalDefinitionQueryResult>
    {
        public string? ProcessType { get; set; }
    }
}
