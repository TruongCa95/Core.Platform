using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Queries.GetListApprovalDefinition
{
    public sealed class GetListApprovalDefinitionQueryHandler : IRequestHandler<GetListApprovalDefinitionQuery, GetListApprovalDefinitionQueryResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ApprovalProcessRegistry _registry;
        private readonly IEnumerable<IOrganizationalResolver> _resolvers;

        public GetListApprovalDefinitionQueryHandler(IUnitOfWork unitOfWork, ApprovalProcessRegistry registry, IEnumerable<IOrganizationalResolver> resolvers)
        {
            _unitOfWork = unitOfWork;
            _registry = registry;
            _resolvers = resolvers;
        }

        public async Task<GetListApprovalDefinitionQueryResult> Handle(GetListApprovalDefinitionQuery request, CancellationToken cancellationToken)
        {
            var result = new GetListApprovalDefinitionQueryResult
            {
                Processes = _registry.Processes.Select(p => ApprovalProcessResult.From(p, _resolvers.Select(r => r.Code))).ToList()
            };
            var query = _unitOfWork.ApprovalDefinitions.GetAll();
            if (!string.IsNullOrWhiteSpace(request.ProcessType)) query = query.Where(d => d.ProcessType == request.ProcessType);
            var definitions = await query.OrderBy(d => d.ProcessType).ThenBy(d => d.ScopeKey).ToListAsync(cancellationToken);
            var ids = definitions.Select(d => d.Id).ToList();
            var versions = await _unitOfWork.ApprovalDefinitionVersions.GetAll().Where(v => ids.Contains(v.DefinitionId)).ToListAsync(cancellationToken);
            var versionIds = versions.Select(v => v.Id).ToList();
            var counts = (await _unitOfWork.ApprovalLevels.GetAll().Where(l => versionIds.Contains(l.DefinitionVersionId)).Select(l => l.DefinitionVersionId).ToListAsync(cancellationToken))
                .GroupBy(id => id).ToDictionary(g => g.Key, g => g.Count());

            result.Definitions = definitions.Select(d => new GetListApprovalDefinitionQueryResult.DefinitionItem
            {
                Id = d.Id, ProcessType = d.ProcessType, OrgUnitId = d.OrgUnitId, Name = d.Name, PublishedVersionId = d.PublishedVersionId,
                Versions = versions.Where(v => v.DefinitionId == d.Id).OrderByDescending(v => v.VersionNo).Select(v => new GetListApprovalDefinitionQueryResult.VersionItem
                {
                    Id = v.Id, VersionNo = v.VersionNo, Status = v.Status, PublishedAt = v.PublishedAt, RetiredAt = v.RetiredAt, VersionToken = v.Version,
                    LevelCount = counts.GetValueOrDefault(v.Id)
                }).ToList()
            }).ToList();
            return result;
        }
    }
}
