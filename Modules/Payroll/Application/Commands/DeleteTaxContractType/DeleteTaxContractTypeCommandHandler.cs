using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Modules.Payroll.Application.Commands.DeleteTaxContractType
{
    public class DeleteTaxContractTypeCommandHandler : IRequestHandler<DeleteTaxContractTypeCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public DeleteTaxContractTypeCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> Handle(DeleteTaxContractTypeCommand request, CancellationToken cancellationToken)
        {
            var type = await _unitOfWork.TaxContractTypes.GetListByCondition(t => t.Id == request.Id && t.IsActive).FirstOrDefaultAsync(cancellationToken);
            if (type == null) return false;
            if (type.IsDefault) throw new ArgumentException("Không xóa được loại mặc định.");

            // A type nobody has ever been given changes no month, locked or not.
            var used = await _unitOfWork.TeacherTaxProfiles.GetAll().AnyAsync(p => p.IsActive && p.ContractTypeId == request.Id, cancellationToken);
            if (used) throw new ArgumentException("Loại hợp đồng này đã được gán cho giáo viên (kể cả các tháng trước) nên không xóa được.");

            // Soft delete keeps the history of what was configured.
            type.IsActive = false;
            type.UpdatedDate = DateTime.UtcNow;
            foreach (var rule in await _unitOfWork.TaxRules.GetListByCondition(r => r.ContractTypeId == request.Id && r.IsActive).ToListAsync(cancellationToken))
            {
                rule.IsActive = false;
                rule.UpdatedDate = DateTime.UtcNow;
            }
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
