using MediatR;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Queries.GetListApprovalEligibleUser
{
    public sealed class GetListApprovalEligibleUserQueryHandler : IRequestHandler<GetListApprovalEligibleUserQuery, IReadOnlyList<ApprovalUserResult>>
    {
        private readonly IApprovalEligibility _eligibility;

        public GetListApprovalEligibleUserQueryHandler(IApprovalEligibility eligibility) => _eligibility = eligibility;

        public async Task<IReadOnlyList<ApprovalUserResult>> Handle(GetListApprovalEligibleUserQuery request, CancellationToken cancellationToken) =>
            (await _eligibility.HoldersAsync(request.OrgUnitId, false, cancellationToken))
            .OrderBy(u => u.DisplayName, StringComparer.CurrentCultureIgnoreCase).Select(u => new ApprovalUserResult(u.Id, u.DisplayName, u.Username)).ToList();
    }
}
