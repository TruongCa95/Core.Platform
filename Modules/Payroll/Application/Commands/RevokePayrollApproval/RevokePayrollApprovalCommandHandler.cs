using BuildingBlocks.Identity;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Payroll.Application.Messages;
using Modules.Payroll.Application.Services;

namespace Modules.Payroll.Application.Commands.RevokePayrollApproval
{
    public class RevokePayrollApprovalCommandHandler : IRequestHandler<RevokePayrollApprovalCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserDirectory _directory;
        private readonly ICurrentUserService _currentUser;
        private readonly PayrollAuditLog _log;

        public RevokePayrollApprovalCommandHandler(IUnitOfWork unitOfWork, IUserDirectory directory, ICurrentUserService currentUser, PayrollAuditLog log)
        {
            _unitOfWork = unitOfWork;
            _directory = directory;
            _currentUser = currentUser;
            _log = log;
        }

        public async Task<bool> Handle(RevokePayrollApprovalCommand request, CancellationToken cancellationToken)
        {
            var payment = await _unitOfWork.PayrollPayments.GetAll().FirstOrDefaultAsync(p =>
                p.IsActive && p.TeacherId == request.TeacherId && p.Year == request.Year && p.Month == request.Month, cancellationToken);
            if (payment == null) return false;
            if (payment.Status == PayrollPaymentStatus.Paid)
                throw new ArgumentException(PayrollMessages.CannotRevokePaid);

            // No row means "waiting for approval", so withdrawing removes it.
            // Its bonuses and penalties go with it: approving again starts from the timesheets.
            var adjustments = await _unitOfWork.PayrollAdjustments.GetListByConditionAsync(a => a.PaymentId == payment.Id);
            if (adjustments.Count > 0) await _unitOfWork.PayrollAdjustments.DeleteByIdsAsync(adjustments.Select(a => a.Id));

            var user = await _currentUser.GetAsync(cancellationToken);
            var teacher = await _directory.FindByIdAsync(user.TenantId, payment.TeacherId, cancellationToken);
            await _log.PaymentAsync(PayrollAuditActions.PaymentRevoked, payment, teacher?.DisplayName, PayrollAuditLog.Describe(payment), null, null, cancellationToken);
            await _unitOfWork.PayrollPayments.DeleteAsync(payment.Id);
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
