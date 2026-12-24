using MediatR;

namespace Modules.Approval.Application.Queries.GetListApprovalProcessSetting
{
    /// <summary>The registered processes and every stored setting. No row for a process means Off.</summary>
    public sealed class GetListApprovalProcessSettingQuery : IRequest<GetListApprovalProcessSettingQueryResult>
    {
    }
}
