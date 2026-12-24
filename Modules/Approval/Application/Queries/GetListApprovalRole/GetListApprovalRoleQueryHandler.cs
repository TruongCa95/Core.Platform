using BuildingBlocks.Identity;
using BuildingBlocks.Messages;
using BuildingBlocks.Models;
using MediatR;

namespace Modules.Approval.Application.Queries.GetListApprovalRole
{
    public sealed class GetListApprovalRoleQueryHandler : IRequestHandler<GetListApprovalRoleQuery, IReadOnlyList<ApprovalRoleResult>>
    {
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;

        public GetListApprovalRoleQueryHandler(IUserDirectory directory, ITenantContext tenant)
        {
            _directory = directory;
            _tenant = tenant;
        }

        public async Task<IReadOnlyList<ApprovalRoleResult>> Handle(GetListApprovalRoleQuery request, CancellationToken cancellationToken) =>
            (await _directory.GetRolesAsync(_tenant.TenantId ?? throw new ArgumentException(SharedMessages.TenantUnknown), cancellationToken))
            .OrderBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase).Select(r => new ApprovalRoleResult(r.Code, r.Name)).ToList();
    }
}
