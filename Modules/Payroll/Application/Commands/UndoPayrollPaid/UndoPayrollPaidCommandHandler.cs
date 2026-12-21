using BuildingBlocks.Identity;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Modules.Payroll.Application.Commands.UndoPayrollPaid
{
    public class UndoPayrollPaidCommandHandler : IRequestHandler<UndoPayrollPaidCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public UndoPayrollPaidCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(UndoPayrollPaidCommand request, CancellationToken cancellationToken)
        {
            var payment = await _unitOfWork.PayrollPayments
                .GetListByCondition(p => p.IsActive && p.TeacherId == request.TeacherId && p.Year == request.Year && p.Month == request.Month)
                .FirstOrDefaultAsync(cancellationToken);
            if (payment == null) return false;
            if (payment.Status != PayrollPaymentStatus.Paid) throw new ArgumentException("Lương tháng này chưa được đánh dấu thanh toán.");

            var user = await _currentUser.GetAsync(cancellationToken);
            // The corrections made when paying go with the mark; the approval's own adjustments stay.
            var corrections = await _unitOfWork.PayrollAdjustments
                .GetListByConditionAsync(a => a.PaymentId == payment.Id && a.Stage == PayrollAdjustmentStage.Payment);
            if (corrections.Count > 0) await _unitOfWork.PayrollAdjustments.DeleteByIdsAsync(corrections.Select(a => a.Id));
            payment.PaidGross = null;
            payment.PaidTax = null;
            payment.PaidNet = null;
            payment.Status = PayrollPaymentStatus.Approved;
            payment.PaidBy = string.Empty;
            payment.PaidAt = null;
            payment.PaidOn = null;
            payment.PaymentNote = string.Empty;
            payment.UpdatedBy = user.Username;
            payment.UpdatedDate = DateTime.UtcNow;
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
