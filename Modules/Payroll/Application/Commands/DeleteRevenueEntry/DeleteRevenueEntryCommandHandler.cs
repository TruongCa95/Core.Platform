using BuildingBlocks.Identity;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Modules.Payroll.Application.Commands.DeleteRevenueEntry
{
    public class DeleteRevenueEntryCommandHandler : IRequestHandler<DeleteRevenueEntryCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public DeleteRevenueEntryCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(DeleteRevenueEntryCommand request, CancellationToken cancellationToken)
        {
            var entry = await _unitOfWork.RevenueEntries.GetListByCondition(e => e.Id == request.Id && e.IsActive).FirstOrDefaultAsync(cancellationToken);
            if (entry == null) return false;

            // Soft delete keeps who entered what.
            var user = await _currentUser.GetAsync(cancellationToken);
            entry.IsActive = false;
            entry.UpdatedBy = user.Username;
            entry.UpdatedDate = DateTime.UtcNow;
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
