using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Queries.GetListApprovalProcessSetting
{
    public sealed class GetListApprovalProcessSettingQueryHandler : IRequestHandler<GetListApprovalProcessSettingQuery, GetListApprovalProcessSettingQueryResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ApprovalProcessRegistry _registry;
        private readonly IEnumerable<IOrganizationalResolver> _resolvers;

        public GetListApprovalProcessSettingQueryHandler(IUnitOfWork unitOfWork, ApprovalProcessRegistry registry, IEnumerable<IOrganizationalResolver> resolvers)
        {
            _unitOfWork = unitOfWork;
            _registry = registry;
            _resolvers = resolvers;
        }

        public async Task<GetListApprovalProcessSettingQueryResult> Handle(GetListApprovalProcessSettingQuery request, CancellationToken cancellationToken)
        {
            var rows = await _unitOfWork.ApprovalProcessSettings.GetAll().OrderBy(s => s.ProcessType).ThenBy(s => s.ScopeKey).ToListAsync(cancellationToken);
            return new GetListApprovalProcessSettingQueryResult
            {
                Processes = _registry.Processes.Select(p => ApprovalProcessResult.From(p, _resolvers.Select(r => r.Code))).ToList(),
                Settings = rows.Select(s => new GetListApprovalProcessSettingQueryResult.SettingItem
                {
                    Id = s.Id, ProcessType = s.ProcessType, OrgUnitId = s.OrgUnitId, Mode = s.Mode, EnabledFromYear = s.EnabledFromYear, EnabledFromMonth = s.EnabledFromMonth,
                    EnabledToYear = s.EnabledToYear, EnabledToMonth = s.EnabledToMonth, Version = s.Version
                }).ToList()
            };
        }
    }
}
