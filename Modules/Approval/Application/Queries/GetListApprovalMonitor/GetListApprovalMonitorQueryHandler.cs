using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Queries.GetListApprovalMonitor
{
    public sealed class GetListApprovalMonitorQueryHandler : IRequestHandler<GetListApprovalMonitorQuery, PagedResult<GetListApprovalMonitorQueryResult>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;

        public GetListApprovalMonitorQueryHandler(IUnitOfWork unitOfWork, IUserDirectory directory, ITenantContext tenant)
        {
            _unitOfWork = unitOfWork;
            _directory = directory;
            _tenant = tenant;
        }

        public async Task<PagedResult<GetListApprovalMonitorQueryResult>> Handle(GetListApprovalMonitorQuery request, CancellationToken cancellationToken)
        {
            var page = Math.Max(1, request.Page);
            var pageSize = Math.Clamp(request.PageSize, 1, 100);
            var result = new PagedResult<GetListApprovalMonitorQueryResult> { Page = page, PageSize = pageSize };
            if (request.Scope.IsNone) return result;

            var query = _unitOfWork.ApprovalInstances.GetAll();
            if (!string.IsNullOrWhiteSpace(request.ProcessType)) query = query.Where(i => i.ProcessType == request.ProcessType);
            if (request.Status is { } status) query = query.Where(i => i.Status == status);
            if (request.Year is { } year) query = query.Where(i => i.Year == year);
            if (request.Month is { } month) query = query.Where(i => i.Month == month);

            List<Domain.Entities.Approval.ApprovalInstance> instances;
            if (request.Scope.IsAll)
            {
                result.TotalCount = await query.CountAsync(cancellationToken);
                instances = await query.OrderByDescending(i => i.SubmittedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
                result.TotalPages = (int)Math.Ceiling(result.TotalCount / (double)pageSize);
            }
            else
            {
                // A request is visible only when every unit it involves is in scope.
                var scope = request.Scope.Units.ToList();
                var outside = _unitOfWork.ApprovalInstanceUnits.GetAll().Where(u => !scope.Contains(u.OrgUnitId)).Select(u => u.InstanceId);
                var inside = _unitOfWork.ApprovalInstanceUnits.GetAll().Select(u => u.InstanceId);
                query = query.Where(i => inside.Contains(i.Id) && !outside.Contains(i.Id));
                result.TotalCount = await query.CountAsync(cancellationToken);
                instances = await query.OrderByDescending(i => i.SubmittedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
                result.TotalPages = (int)Math.Ceiling(result.TotalCount / (double)pageSize);
            }
            if (instances.Count == 0) return result;

            var ids = instances.Select(i => i.Id).ToList();
            var open = (await _unitOfWork.ApprovalTasks.GetAll().Where(t => ids.Contains(t.InstanceId)
                    && (t.Status == ApprovalTaskStatus.Pending || t.Status == ApprovalTaskStatus.NeedsAssignment)).ToListAsync(cancellationToken))
                .GroupBy(t => t.InstanceId).ToDictionary(g => g.Key, g => g.OrderBy(t => t.LevelOrder).First());
            var submitters = instances.Select(i => i.SubmittedByUserId).Distinct().ToList();
            var names = (await _directory.GetByIdsAsync(_tenant.TenantId ?? string.Empty, submitters, cancellationToken)).ToDictionary(u => u.Id, u => u.DisplayName);
            result.Items = instances.Select(i =>
            {
                open.TryGetValue(i.Id, out var task);
                return new GetListApprovalMonitorQueryResult
                {
                    InstanceId = i.Id, ProcessType = i.ProcessType, DisplayName = ApprovalSnapshotJson.ReadName(i.SnapshotJson), Title = ApprovalSnapshotJson.ReadTitle(i.SnapshotJson),
                    Status = i.Status, AttemptNo = i.AttemptNo, Year = i.Year, Month = i.Month, SubmittedAt = i.SubmittedAt,
                    SubmittedByName = names.GetValueOrDefault(i.SubmittedByUserId, string.Empty), UnitCount = i.UnitCount, CurrentLevelLabel = task?.LevelLabel,
                    NeedsAssignment = task?.Status == ApprovalTaskStatus.NeedsAssignment || i.Status == ApprovalInstanceStatus.NeedsAssignment
                };
            }).ToList();
            return result;
        }
    }
}
