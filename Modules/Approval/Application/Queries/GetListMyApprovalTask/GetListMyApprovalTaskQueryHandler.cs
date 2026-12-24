using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Queries.GetListMyApprovalTask
{
    public sealed class GetListMyApprovalTaskQueryHandler : IRequestHandler<GetListMyApprovalTaskQuery, PagedResult<GetListMyApprovalTaskQueryResult>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;

        public GetListMyApprovalTaskQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IUserDirectory directory, ITenantContext tenant)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _directory = directory;
            _tenant = tenant;
        }

        public async Task<PagedResult<GetListMyApprovalTaskQueryResult>> Handle(GetListMyApprovalTaskQuery request, CancellationToken cancellationToken)
        {
            var page = Math.Max(1, request.Page);
            var pageSize = Math.Clamp(request.PageSize, 1, 100);
            var result = new PagedResult<GetListMyApprovalTaskQueryResult> { Page = page, PageSize = pageSize };
            if (request.Scope.IsNone) return result;

            var me = (await _currentUser.GetAsync(cancellationToken)).UserId;
            var taskIds = await _unitOfWork.ApprovalTaskCandidates.GetAll().Where(c => c.UserId == me && c.IsCurrent).Select(c => c.TaskId).ToListAsync(cancellationToken);
            if (taskIds.Count == 0) return result;

            var tasks = await _unitOfWork.ApprovalTasks.GetAll().Where(t => taskIds.Contains(t.Id) && t.Status == ApprovalTaskStatus.Pending).ToListAsync(cancellationToken);
            var instanceIds = tasks.Select(t => t.InstanceId).Distinct().ToList();
            var instances = (await _unitOfWork.ApprovalInstances.GetAll()
                .Where(i => instanceIds.Contains(i.Id) && i.Status == ApprovalInstanceStatus.InProgress).ToListAsync(cancellationToken))
                .Where(i => request.ProcessType == null || i.ProcessType == request.ProcessType).ToDictionary(i => i.Id);
            var units = (await _unitOfWork.ApprovalInstanceUnits.GetAll().Where(u => instanceIds.Contains(u.InstanceId)).ToListAsync(cancellationToken))
                .GroupBy(u => u.InstanceId).ToDictionary(g => g.Key, g => g.Select(u => u.OrgUnitId).ToList());

            var visible = tasks.Where(t => instances.ContainsKey(t.InstanceId)
                    && (units.TryGetValue(t.InstanceId, out var list) ? list.All(u => request.Scope.Includes(u)) : request.Scope.IsAll))
                .OrderBy(t => instances[t.InstanceId].SubmittedAt).ToList();
            result.TotalCount = visible.Count;
            result.TotalPages = (int)Math.Ceiling(visible.Count / (double)pageSize);
            var pageRows = visible.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            if (pageRows.Count == 0) return result;

            var submitterIds = pageRows.Select(t => instances[t.InstanceId].SubmittedByUserId).Distinct().ToList();
            var names = (await _directory.GetByIdsAsync(_tenant.TenantId ?? string.Empty, submitterIds, cancellationToken)).ToDictionary(u => u.Id, u => u.DisplayName);
            result.Items = pageRows.Select(t =>
            {
                var i = instances[t.InstanceId];
                return new GetListMyApprovalTaskQueryResult
                {
                    TaskId = t.Id, TaskVersion = t.Version, InstanceId = i.Id, ProcessType = i.ProcessType, DisplayName = ApprovalSnapshotJson.ReadName(i.SnapshotJson),
                    Title = ApprovalSnapshotJson.ReadTitle(i.SnapshotJson), LevelLabel = t.LevelLabel, LevelOrder = t.LevelOrder, Year = i.Year, Month = i.Month,
                    SubmittedAt = i.SubmittedAt, SubmittedByName = names.GetValueOrDefault(i.SubmittedByUserId, string.Empty), SubmittedOnBehalf = i.SubmittedOnBehalf
                };
            }).ToList();
            return result;
        }
    }
}
