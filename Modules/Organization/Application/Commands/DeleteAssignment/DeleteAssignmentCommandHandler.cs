using BuildingBlocks.Helpers;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Application.Messages;
using Modules.Organization.Application.Services;

namespace Modules.Organization.Application.Commands.DeleteAssignment
{
    public sealed class DeleteAssignmentCommandHandler : IRequestHandler<DeleteAssignmentCommand, Unit>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly OrganizationAuditLog _log;

        public DeleteAssignmentCommandHandler(IUnitOfWork unitOfWork, OrganizationAuditLog log)
        {
            _unitOfWork = unitOfWork;
            _log = log;
        }

        public async Task<Unit> Handle(DeleteAssignmentCommand request, CancellationToken cancellationToken)
        {
            var assignment = await _unitOfWork.EmployeeAssignments.GetAll().FirstOrDefaultAsync(a => a.Id == request.Id && a.IsActive, cancellationToken);
            if (assignment == null || !request.Scope.Includes(assignment.OrgUnitId))
                throw new KeyNotFoundException(OrganizationMessages.AssignmentNotFound);
            if (assignment.EffectiveFrom.Date <= VietnamTime.Today)
                throw new ArgumentException(OrganizationMessages.AssignmentStartedCannotDelete);

            var employeeName = await _unitOfWork.Employees.GetAll().Where(e => e.Id == assignment.EmployeeId).Select(e => e.FullName)
                .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;
            var positionName = await _unitOfWork.Positions.GetAll().Where(p => p.Id == assignment.PositionId).Select(p => p.Name)
                .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;
            await _log.AssignmentAsync(AssignmentChange.Deleted, assignment, employeeName, positionName,
                OrganizationAuditLog.Describe(assignment, positionName), cancellationToken);
            await _unitOfWork.EmployeeAssignments.DeleteAsync(assignment.Id);
            await _unitOfWork.CompleteAsync();
            return Unit.Value;
        }
    }
}
