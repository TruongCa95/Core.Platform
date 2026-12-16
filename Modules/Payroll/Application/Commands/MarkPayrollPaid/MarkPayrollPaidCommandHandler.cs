using BuildingBlocks.Helpers;
using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Payroll.Contracts;
using static Modules.Payroll.Application.Services.PayrollPayments;

namespace Modules.Payroll.Application.Commands.MarkPayrollPaid
{
    public class MarkPayrollPaidCommandHandler : IRequestHandler<MarkPayrollPaidCommand, PayrollActionResultDTO>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly INotificationService _notifications;

        public MarkPayrollPaidCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IUserDirectory directory, INotificationService notifications)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _directory = directory;
            _notifications = notifications;
        }

        public async Task<PayrollActionResultDTO> Handle(MarkPayrollPaidCommand request, CancellationToken cancellationToken)
        {
            var ids = request.TeacherIds.Distinct().ToList();
            var paidOn = (request.PaidOn ?? VietnamTime.Today).Date;

            var user = await _currentUser.GetAsync(cancellationToken);
            // Tracked: these rows are changed.
            var payments = await _unitOfWork.PayrollPayments
                .GetListByCondition(p => p.IsActive && p.Year == request.Year && p.Month == request.Month && ids.Contains(p.TeacherId))
                .ToListAsync(cancellationToken);

            var skipped = new List<PayrollSkippedDTO>();
            var paid = new List<(Guid TeacherId, decimal Net)>();
            var now = DateTime.UtcNow;
            foreach (var id in ids)
            {
                var payment = payments.FirstOrDefault(p => p.TeacherId == id);
                if (payment == null) { skipped.Add(new(id, "Chưa được duyệt thanh toán.")); continue; }
                if (payment.Status == PayrollPaymentStatus.Paid) { skipped.Add(new(id, "Đã được đánh dấu thanh toán trước đó.")); continue; }

                payment.Status = PayrollPaymentStatus.Paid;
                payment.PaidBy = user.Username;
                payment.PaidAt = now;
                payment.PaidOn = paidOn;
                payment.PaymentNote = request.Note?.Trim() ?? string.Empty;
                payment.UpdatedBy = user.Username;
                payment.UpdatedDate = now;
                paid.Add((id, payment.Net));
            }

            if (paid.Count > 0)
            {
                var people = (await _directory.GetByIdsAsync(user.TenantId, paid.Select(p => p.TeacherId).ToList(), cancellationToken)).ToDictionary(u => u.Id);
                foreach (var (teacherId, net) in paid)
                {
                    if (!people.TryGetValue(teacherId, out var teacher)) continue;
                    await _notifications.NotifyAsync(new[] { teacher }, new NotificationMessage(
                        "PAYROLL_PAID",
                        $"Lương tháng {request.Month}/{request.Year} đã được thanh toán",
                        $"Lương tháng {request.Month}/{request.Year} của bạn đã được thanh toán ngày {paidOn:dd/MM/yyyy}: thực nhận {MoneyFormat.Vnd(net)}.",
                        request.Year, request.Month, teacherId), cancellationToken);
                }
            }

            // The payments and their notifications are saved together.
            await _unitOfWork.CompleteAsync();
            return new PayrollActionResultDTO(paid.Count, skipped);
        }
    }
}
