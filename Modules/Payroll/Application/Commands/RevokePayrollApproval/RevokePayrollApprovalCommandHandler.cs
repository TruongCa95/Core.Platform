using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Modules.Payroll.Application.Commands.RevokePayrollApproval
{
    public class RevokePayrollApprovalCommandHandler : IRequestHandler<RevokePayrollApprovalCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public RevokePayrollApprovalCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> Handle(RevokePayrollApprovalCommand request, CancellationToken cancellationToken)
        {
            var payment = await _unitOfWork.PayrollPayments.GetAll().FirstOrDefaultAsync(p =>
                p.IsActive && p.TeacherId == request.TeacherId && p.Year == request.Year && p.Month == request.Month, cancellationToken);
            if (payment == null) return false;
            if (payment.Status == PayrollPaymentStatus.Paid)
                throw new ArgumentException("Lương tháng này đã được thanh toán. Hãy hủy đánh dấu \"Đã thanh toán\" trước khi hủy duyệt.");

            // No row means "waiting for approval", so withdrawing removes it.
            // Its bonuses and penalties go with it: approving again starts from the timesheets.
            var adjustments = await _unitOfWork.PayrollAdjustments.GetListByConditionAsync(a => a.PaymentId == payment.Id);
            if (adjustments.Count > 0) await _unitOfWork.PayrollAdjustments.DeleteByIdsAsync(adjustments.Select(a => a.Id));
            await _unitOfWork.PayrollPayments.DeleteAsync(payment.Id);
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
