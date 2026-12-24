using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Approval.Application.Messages;
using Modules.Approval.Application.Services;

namespace Modules.Approval.Application.Queries.GetListApprovalAssignee
{
    public sealed class GetListApprovalAssigneeQueryHandler : IRequestHandler<GetListApprovalAssigneeQuery, IReadOnlyList<ApprovalUserResult>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IApprovalEligibility _eligibility;
        private readonly IUserDirectory _directory;
        private readonly ITenantContext _tenant;
        private readonly ICurrentUserService _currentUser;

        public GetListApprovalAssigneeQueryHandler(IUnitOfWork unitOfWork, IApprovalEligibility eligibility, IUserDirectory directory, ITenantContext tenant, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _eligibility = eligibility;
            _directory = directory;
            _tenant = tenant;
            _currentUser = currentUser;
        }

        public async Task<IReadOnlyList<ApprovalUserResult>> Handle(GetListApprovalAssigneeQuery request, CancellationToken cancellationToken)
        {
            var instance = await _unitOfWork.ApprovalInstances.GetAll().FirstOrDefaultAsync(i => i.Id == request.InstanceId, cancellationToken)
                           ?? throw new KeyNotFoundException(ApprovalMessages.InstanceNotFound);
            var task = await _unitOfWork.ApprovalTasks.GetAll().FirstOrDefaultAsync(t => t.InstanceId == instance.Id
                           && (t.Status == ApprovalTaskStatus.Pending || t.Status == ApprovalTaskStatus.NeedsAssignment), cancellationToken);
            if (task == null) return Array.Empty<ApprovalUserResult>();
            var level = await _unitOfWork.ApprovalLevels.GetAll().FirstAsync(l => l.DefinitionVersionId == instance.DefinitionVersionId && l.Order == task.LevelOrder, cancellationToken);
            var units = await _unitOfWork.ApprovalInstanceUnits.GetAll().Where(u => u.InstanceId == instance.Id).Select(u => u.OrgUnitId).ToListAsync(cancellationToken);
            var scope = ApprovalScope.Units(level, units);
            if (scope == null) return Array.Empty<ApprovalUserResult>();

            var approvers = await _unitOfWork.ApprovalActions.GetAll().Where(a => a.InstanceId == instance.Id && a.Kind == ApprovalActionKind.Approved && a.ActorUserId != null)
                .Select(a => a.ActorUserId!.Value).ToListAsync(cancellationToken);
            var me = (await _currentUser.GetAsync(cancellationToken)).UserId;
            var ids = (await _eligibility.EligibleInAllAsync(scope, false, cancellationToken))
                .Where(id => id != me && ApprovalSeparationOfDuties.Check(id, instance.SubjectUserId, instance.SubmittedByUserId, approvers) == null).ToList();
            if (ids.Count == 0) return Array.Empty<ApprovalUserResult>();
            return (await _directory.GetByIdsAsync(_tenant.TenantId ?? string.Empty, ids, cancellationToken))
                .OrderBy(u => u.DisplayName, StringComparer.CurrentCultureIgnoreCase).Select(u => new ApprovalUserResult(u.Id, u.DisplayName, u.Username)).ToList();
        }
    }
}
