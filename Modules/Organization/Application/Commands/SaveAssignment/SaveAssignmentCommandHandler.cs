using System.Data;
using BuildingBlocks.Models;
using Domain.Entities.Organization;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Application.Messages;

namespace Modules.Organization.Application.Commands.SaveAssignment
{
    public sealed class SaveAssignmentCommandHandler : IRequestHandler<SaveAssignmentCommand, Guid>
    {
        private readonly IUnitOfWork _unitOfWork;

        public SaveAssignmentCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<Guid> Handle(SaveAssignmentCommand request, CancellationToken cancellationToken)
        {
            if (!request.Scope.Includes(request.OrgUnitId)) throw new OperationNotAllowedException();

            EmployeeAssignment assignment;
            if (request.Id is { } id)
            {
                // Tracked (not GetAll, which is read only): the changes below are saved by CompleteAsync.
                assignment = await _unitOfWork.EmployeeAssignments.GetListByCondition(a => a.Id == id && a.IsActive).FirstOrDefaultAsync(cancellationToken)
                             ?? throw new KeyNotFoundException(OrganizationMessages.AssignmentNotFound);
                // Moving an assignment needs the scope of the unit it leaves too.
                if (!request.Scope.Includes(assignment.OrgUnitId)) throw new KeyNotFoundException(OrganizationMessages.AssignmentNotFound);
                if (assignment.EmployeeId != request.EmployeeId) throw new ArgumentException(OrganizationMessages.AssignmentNotFound);
            }
            else
            {
                if (!await _unitOfWork.Employees.GetAll().AnyAsync(e => e.Id == request.EmployeeId, cancellationToken))
                    throw new KeyNotFoundException(OrganizationMessages.EmployeeNotFound);
                assignment = new EmployeeAssignment { EmployeeId = request.EmployeeId };
                await _unitOfWork.EmployeeAssignments.AddAsync(assignment);
            }

            var position = await _unitOfWork.Positions.GetAll().FirstOrDefaultAsync(p => p.Id == request.PositionId, cancellationToken)
                           ?? throw new KeyNotFoundException(OrganizationMessages.PositionNotFound);
            if (!position.IsActive && position.Id != assignment.PositionId) throw new ArgumentException(OrganizationMessages.PositionInactive);

            var from = request.EffectiveFrom.Date;
            var to = request.EffectiveTo?.Date;
            var others = await _unitOfWork.EmployeeAssignments.GetAll()
                .Where(a => a.IsActive && a.Id != assignment.Id && a.EmployeeId == request.EmployeeId
                            && a.OrgUnitId == request.OrgUnitId && a.PositionId == request.PositionId)
                .ToListAsync(cancellationToken);
            if (others.Any(a => a.Overlaps(from, to))) throw new DuplicateNameException(OrganizationMessages.AssignmentOverlaps);

            assignment.OrgUnitId = request.OrgUnitId;
            assignment.PositionId = request.PositionId;
            assignment.EffectiveFrom = from;
            assignment.EffectiveTo = to;
            assignment.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
            assignment.UpdatedDate = DateTime.UtcNow;

            await _unitOfWork.CompleteAsync();
            return assignment.Id;
        }
    }
}
