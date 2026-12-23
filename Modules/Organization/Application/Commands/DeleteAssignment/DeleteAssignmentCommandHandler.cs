using BuildingBlocks.Helpers;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Organization.Application.Messages;

namespace Modules.Organization.Application.Commands.DeleteAssignment
{
    public sealed class DeleteAssignmentCommandHandler : IRequestHandler<DeleteAssignmentCommand, Unit>
    {
        private readonly IUnitOfWork _unitOfWork;

        public DeleteAssignmentCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<Unit> Handle(DeleteAssignmentCommand request, CancellationToken cancellationToken)
        {
            var assignment = await _unitOfWork.EmployeeAssignments.GetAll().FirstOrDefaultAsync(a => a.Id == request.Id && a.IsActive, cancellationToken);
            if (assignment == null || !request.Scope.Includes(assignment.OrgUnitId))
                throw new KeyNotFoundException(OrganizationMessages.AssignmentNotFound);
            if (assignment.EffectiveFrom.Date <= VietnamTime.Today)
                throw new ArgumentException(OrganizationMessages.AssignmentStartedCannotDelete);

            await _unitOfWork.EmployeeAssignments.DeleteAsync(assignment.Id);
            await _unitOfWork.CompleteAsync();
            return Unit.Value;
        }
    }
}
