using System.Data;
using BuildingBlocks.Models;
using Domain.Entities.Organization;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Application.Messages;
using Modules.Organization.Application.Services;

namespace Modules.Organization.Application.Commands.SaveAssignment
{
    public sealed class SaveAssignmentCommandHandler : IRequestHandler<SaveAssignmentCommand, Guid>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly OrganizationAuditLog _log;
        private readonly OrgUnitBranch _branch;

        public SaveAssignmentCommandHandler(IUnitOfWork unitOfWork, OrganizationAuditLog log, OrgUnitBranch branch)
        {
            _unitOfWork = unitOfWork;
            _log = log;
            _branch = branch;
        }

        public async Task<Guid> Handle(SaveAssignmentCommand request, CancellationToken cancellationToken)
        {
            if (!request.Scope.Includes(request.OrgUnitId)) throw new OperationNotAllowedException();

            var employeeName = await _unitOfWork.Employees.GetAll().Where(e => e.Id == request.EmployeeId).Select(e => e.FullName)
                                   .FirstOrDefaultAsync(cancellationToken)
                               ?? throw new KeyNotFoundException(OrganizationMessages.EmployeeNotFound);

            EmployeeAssignment assignment;
            string? before = null;
            bool wasOpenEnded = false;
            if (request.Id is { } id)
            {
                // Tracked (not GetAll, which is read only): the changes below are saved by CompleteAsync.
                assignment = await _unitOfWork.EmployeeAssignments.GetListByCondition(a => a.Id == id && a.IsActive).FirstOrDefaultAsync(cancellationToken)
                             ?? throw new KeyNotFoundException(OrganizationMessages.AssignmentNotFound);
                // Moving an assignment needs the scope of the unit it leaves too.
                if (!request.Scope.Includes(assignment.OrgUnitId)) throw new KeyNotFoundException(OrganizationMessages.AssignmentNotFound);
                if (assignment.EmployeeId != request.EmployeeId) throw new ArgumentException(OrganizationMessages.AssignmentNotFound);
                var oldPositionName = await _unitOfWork.Positions.GetAll().Where(p => p.Id == assignment.PositionId).Select(p => p.Name)
                    .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;
                before = OrganizationAuditLog.Describe(assignment, oldPositionName);
                wasOpenEnded = assignment.EffectiveTo == null;
            }
            else
            {
                assignment = new EmployeeAssignment { EmployeeId = request.EmployeeId };
                await _unitOfWork.EmployeeAssignments.AddAsync(assignment);
            }

            var position = await _unitOfWork.Positions.GetAll().FirstOrDefaultAsync(p => p.Id == request.PositionId, cancellationToken)
                           ?? throw new KeyNotFoundException(OrganizationMessages.PositionNotFound);
            if (!position.IsActive && position.Id != assignment.PositionId) throw new ArgumentException(OrganizationMessages.PositionInactive);

            var from = request.EffectiveFrom.Date;
            var to = request.EffectiveTo?.Date;
            // The same position twice is refused in the unit itself and anywhere on its branch (a center and its sub-units).
            var branch = (await _branch.OfAsync(request.OrgUnitId, cancellationToken)).ToList();
            var others = await _unitOfWork.EmployeeAssignments.GetAll()
                .Where(a => a.IsActive && a.Id != assignment.Id && a.EmployeeId == request.EmployeeId
                            && branch.Contains(a.OrgUnitId) && a.PositionId == request.PositionId)
                .ToListAsync(cancellationToken);
            var clash = others.FirstOrDefault(a => a.Overlaps(from, to));
            if (clash != null)
                throw new DuplicateNameException(clash.OrgUnitId == request.OrgUnitId
                    ? OrganizationMessages.AssignmentOverlaps : OrganizationMessages.AssignmentOverlapsBranch);

            assignment.OrgUnitId = request.OrgUnitId;
            assignment.PositionId = request.PositionId;
            assignment.EffectiveFrom = from;
            assignment.EffectiveTo = to;
            assignment.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
            assignment.UpdatedDate = DateTime.UtcNow;

            var change = before == null ? AssignmentChange.Created
                : wasOpenEnded && assignment.EffectiveTo != null ? AssignmentChange.Ended
                : AssignmentChange.Updated;
            await _log.AssignmentAsync(change, assignment, employeeName, position.Name, before, cancellationToken);
            await _unitOfWork.CompleteAsync();
            return assignment.Id;
        }
    }
}
