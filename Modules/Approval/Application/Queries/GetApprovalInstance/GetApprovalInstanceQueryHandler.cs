using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Application.Messages;
using Modules.Approval.Application.Services;
using Modules.Approval.Authorization;
using Modules.Approval.Contracts;

namespace Modules.Approval.Application.Queries.GetApprovalInstance
{
    public sealed class GetApprovalInstanceQueryHandler : IRequestHandler<GetApprovalInstanceQuery, GetApprovalInstanceQueryResult>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;
        private readonly IPermissionService _permissions;
        private readonly ApprovalProcessRegistry _registry;

        public GetApprovalInstanceQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IUserDirectory directory, ITenantContext tenant,
            IPermissionService permissions, ApprovalProcessRegistry registry)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _directory = directory;
            _tenant = tenant;
            _permissions = permissions;
            _registry = registry;
        }

        public async Task<GetApprovalInstanceQueryResult> Handle(GetApprovalInstanceQuery request, CancellationToken cancellationToken)
        {
            // Not found and not allowed look the same, so the existence of a request is not revealed.
            var instance = await _unitOfWork.ApprovalInstances.GetAll().FirstOrDefaultAsync(i => i.Id == request.InstanceId, cancellationToken)
                           ?? throw new KeyNotFoundException(ApprovalMessages.InstanceNotFound);
            var units = await _unitOfWork.ApprovalInstanceUnits.GetAll().Where(u => u.InstanceId == instance.Id).ToListAsync(cancellationToken);
            var inScope = units.Count == 0 ? request.Scope.IsAll : units.All(u => request.Scope.Includes(u.OrgUnitId));
            if (!inScope) throw new KeyNotFoundException(ApprovalMessages.InstanceNotFound);

            var me = (await _currentUser.GetAsync(cancellationToken)).UserId;
            var tasks = await _unitOfWork.ApprovalTasks.GetAll().Where(t => t.InstanceId == instance.Id).OrderBy(t => t.LevelOrder).ToListAsync(cancellationToken);
            var taskIds = tasks.Select(t => t.Id).ToList();
            var candidates = await _unitOfWork.ApprovalTaskCandidates.GetAll().Where(c => taskIds.Contains(c.TaskId)).OrderBy(c => c.AddedAt).ToListAsync(cancellationToken);
            var canManage = await _permissions.HasAsync(ApprovalAuthorizationCatalog.TaskManage, cancellationToken);

            var isParty = candidates.Any(c => c.UserId == me) || instance.SubjectUserId == me || instance.SubmittedByUserId == me;
            if (!request.ViaMonitor && !isParty && !canManage) throw new KeyNotFoundException(ApprovalMessages.InstanceNotFound);

            var actions = await _unitOfWork.ApprovalActions.GetAll().Where(a => a.InstanceId == instance.Id).OrderBy(a => a.OccurredAt).ToListAsync(cancellationToken);
            var userIds = candidates.Select(c => c.UserId).Concat(actions.Where(a => a.ActorUserId != null).Select(a => a.ActorUserId!.Value))
                .Append(instance.SubmittedByUserId).Distinct().ToList();
            var tenantId = _tenant.TenantId ?? string.Empty;
            var names = (await _directory.GetByIdsAsync(tenantId, userIds, cancellationToken)).ToDictionary(u => u.Id, u => u.DisplayName);
            var unitIds = units.Select(u => u.OrgUnitId).ToHashSet();
            var unitNames = unitIds.Count == 0 ? new Dictionary<Guid, string>()
                : (await _directory.GetOrgUnitsAsync(tenantId, cancellationToken)).Where(u => unitIds.Contains(u.Id)).ToDictionary(u => u.Id, u => u.Name);

            var taskOrder = tasks.ToDictionary(t => t.Id, t => t.LevelOrder);
            var mine = tasks.FirstOrDefault(t => t.Status == ApprovalTaskStatus.Pending && instance.Status == ApprovalInstanceStatus.InProgress
                                                 && candidates.Any(c => c.TaskId == t.Id && c.UserId == me && c.IsCurrent));
            ApprovalBusinessLink? link = null;
            if (_registry.IsRunnable(instance.ProcessType))
            {
                link = _registry.FindAdapter(instance.ProcessType)!.GetSafeBusinessLink(new ApprovalSubject(instance.BusinessKey, instance.SubjectUserId, instance.SubjectEmployeeId,
                    ApprovalSnapshotJson.ReadName(instance.SnapshotJson), instance.Year, instance.Month, units.Select(u => new ApprovalUnitRef(u.OrgUnitId, u.Source)).ToList()));
            }

            return new GetApprovalInstanceQueryResult
            {
                InstanceId = instance.Id, ProcessType = instance.ProcessType, DisplayName = ApprovalSnapshotJson.ReadName(instance.SnapshotJson),
                Title = ApprovalSnapshotJson.ReadTitle(instance.SnapshotJson), Counts = ApprovalSnapshotJson.ReadCounts(instance.SnapshotJson).ToDictionary(p => p.Key, p => p.Value),
                Status = instance.Status, AttemptNo = instance.AttemptNo, Year = instance.Year, Month = instance.Month, SubmittedAt = instance.SubmittedAt,
                SubmittedByName = names.GetValueOrDefault(instance.SubmittedByUserId, string.Empty), SubmittedOnBehalf = instance.SubmittedOnBehalf,
                OnBehalfReasonCode = instance.OnBehalfReasonCode, OnBehalfNote = instance.OnBehalfNote, InstanceVersion = instance.Version,
                MyTaskId = mine?.Id, MyTaskVersion = mine?.Version, CanManage = canManage, BusinessRoute = link?.Route, BusinessQuery = link?.Query,
                Units = units.Select(u => new GetApprovalInstanceQueryResult.UnitItem { OrgUnitId = u.OrgUnitId, Name = unitNames.GetValueOrDefault(u.OrgUnitId, string.Empty), Source = u.Source }).ToList(),
                Levels = tasks.Select(t => new GetApprovalInstanceQueryResult.LevelItem
                {
                    TaskId = t.Id, LevelOrder = t.LevelOrder, Label = t.LevelLabel, Status = t.Status, TaskVersion = t.Version, NeedsAssignmentReason = t.NeedsAssignmentReason,
                    AssigneeUserId = t.AssigneeUserId,
                    Candidates = candidates.Where(c => c.TaskId == t.Id).Select(c => new GetApprovalInstanceQueryResult.CandidateItem
                        { UserId = c.UserId, DisplayName = names.GetValueOrDefault(c.UserId, string.Empty), IsCurrent = c.IsCurrent }).ToList()
                }).ToList(),
                Actions = actions.Select(a => new GetApprovalInstanceQueryResult.ActionItem
                {
                    Kind = a.Kind, Text = ApprovalMessages.AuditActionText(a.Kind.ToString()), ActorName = a.ActorUserId is { } actor ? names.GetValueOrDefault(actor, string.Empty) : string.Empty,
                    Reason = a.Reason, LevelOrder = a.TaskId is { } tid && taskOrder.TryGetValue(tid, out var order) ? order : null, OccurredAt = a.OccurredAt
                }).ToList()
            };
        }
    }
}
