using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Application.Messages;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Queries.GetApprovalVersion
{
    public sealed class GetApprovalVersionQueryHandler : IRequestHandler<GetApprovalVersionQuery, GetApprovalVersionQueryResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;

        public GetApprovalVersionQueryHandler(IUnitOfWork unitOfWork, IUserDirectory directory, ITenantContext tenant)
        {
            _unitOfWork = unitOfWork;
            _directory = directory;
            _tenant = tenant;
        }

        public async Task<GetApprovalVersionQueryResult> Handle(GetApprovalVersionQuery request, CancellationToken cancellationToken)
        {
            var definition = await _unitOfWork.ApprovalDefinitions.GetAll().FirstOrDefaultAsync(d => d.Id == request.DefinitionId, cancellationToken)
                             ?? throw new KeyNotFoundException(ApprovalMessages.DefinitionNotFound);
            var version = await _unitOfWork.ApprovalDefinitionVersions.GetAll().FirstOrDefaultAsync(v => v.Id == request.VersionId && v.DefinitionId == definition.Id, cancellationToken)
                          ?? throw new KeyNotFoundException(ApprovalMessages.VersionNotFound);
            var levels = await _unitOfWork.ApprovalLevels.GetAll().Where(l => l.DefinitionVersionId == version.Id).OrderBy(l => l.Order).ToListAsync(cancellationToken);
            var userIds = levels.SelectMany(l => ApprovalLists.SplitGuids(l.UserIds)).Distinct().ToList();
            var users = userIds.Count == 0 ? new List<DirectoryUser>() : (await _directory.GetByIdsAsync(_tenant.TenantId ?? string.Empty, userIds, cancellationToken)).ToList();

            return new GetApprovalVersionQueryResult
            {
                DefinitionId = definition.Id, VersionId = version.Id, VersionNo = version.VersionNo, Status = version.Status, ProcessType = definition.ProcessType,
                Name = definition.Name, OrgUnitId = definition.OrgUnitId, AllowSelfSubmit = version.AllowSelfSubmit, AllowOnBehalf = version.AllowOnBehalf,
                OnBehalfReasonCodes = ApprovalLists.Split(version.OnBehalfReasonCodes).ToList(), OnBehalfRequiresNote = version.OnBehalfRequiresNote,
                VersionToken = version.Version, PublishedAt = version.PublishedAt, Levels = levels.Select(ApprovalLevelMapper.ToDto).ToList(),
                Users = users.Select(u => new ApprovalUserResult(u.Id, u.DisplayName, u.Username)).ToList()
            };
        }
    }
}
