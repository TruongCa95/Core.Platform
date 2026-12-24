using BuildingBlocks.Helpers;
using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Payroll.Contracts;
using Modules.Payroll.Application.Messages;
using Modules.Payroll.Application.Services;
using static Modules.Payroll.Application.Services.PayrollPayments;

namespace Modules.Payroll.Application.Commands.MarkPayrollPaid
{
    public class MarkPayrollPaidCommandHandler : IRequestHandler<MarkPayrollPaidCommand, PayrollActionResultDTO>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly INotificationService _notifications;
        private readonly ITaxService _tax;
        private readonly PayrollAuditLog _log;

        public MarkPayrollPaidCommandHandler(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IUserDirectory directory, INotificationService notifications, ITaxService tax,
            PayrollAuditLog log)
        {
            _log = log;
            _tax = tax;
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

            var adjustmentsOf = request.Adjustments.GroupBy(a => a.TeacherId).ToDictionary(g => g.Key, g => g.ToList());
            var plans = await _tax.ResolveAsync(
                adjustmentsOf.Keys.Select(t => ((Guid?)t, request.Year, request.Month)), cancellationToken);
            // The approval's own adjustments, to list every amount in the teacher's notification.
            var paymentIds = payments.Select(p => p.Id).ToList();
            var approvalAdjustments = (await _unitOfWork.PayrollAdjustments.GetAll()
                    .Where(a => a.IsActive && paymentIds.Contains(a.PaymentId))
                    .ToListAsync(cancellationToken))
                .ToLookup(a => a.PaymentId);

            var skipped = new List<PayrollSkippedDTO>();
            var paid = new List<(Guid TeacherId, decimal Net, List<string> Lines)>();
            var paidBefore = new Dictionary<Guid, string>();
            var now = DateTime.UtcNow;
            foreach (var id in ids)
            {
                var payment = payments.FirstOrDefault(p => p.TeacherId == id);
                if (payment == null) { skipped.Add(new(id, PayrollMessages.NotApprovedYet)); continue; }
                if (payment.Status == PayrollPaymentStatus.Paid) { skipped.Add(new(id, PayrollMessages.AlreadyMarkedPaid)); continue; }

                var adjustments = adjustmentsOf.GetValueOrDefault(id) ?? new List<PayrollAdjustmentInput>();
                var plan = plans.TryGetValue((id, request.Year, request.Month), out var found) ? found : TaxPlan.Fallback;
                // What the approval added into net is carried over; corrections now may move the gross (taxed again) or the net.
                var carriedNet = payment.Net - (payment.Gross - payment.Tax);
                var (paidGross, paidTax, paidNet) = PayrollAdjustments.Apply(payment.Gross, payment.Tax, carriedNet, plan, PayrollAdjustments.Of(adjustments));
                if (paidNet < 0) { skipped.Add(new(id, PayrollAdjustments.NegativeNetMessage)); continue; }

                var before = PayrollAuditLog.Describe(payment);
                payment.PaidGross = paidGross;
                payment.PaidTax = paidTax;
                payment.PaidNet = paidNet;
                payment.Status = PayrollPaymentStatus.Paid;
                payment.PaidBy = user.Username;
                payment.PaidAt = now;
                payment.PaidOn = paidOn;
                payment.PaymentNote = request.Note?.Trim() ?? string.Empty;
                payment.UpdatedBy = user.Username;
                payment.UpdatedDate = now;
                foreach (var a in adjustments)
                {
                    await _unitOfWork.PayrollAdjustments.AddAsync(PayrollAdjustments.ToRow(a, payment, PayrollAdjustmentStage.Payment, user.Username, now));
                }
                var lines = approvalAdjustments[payment.Id].Select(a => PayrollAdjustments.Describe(a.Kind, a.Target, a.Amount, a.Reason))
                    .Concat(adjustments.Select(a => PayrollAdjustments.Describe(a.Kind, a.Target, a.Amount, a.Reason)))
                    .ToList();
                paid.Add((id, paidNet, lines));
                paidBefore[payment.Id] = before;
            }

            if (paid.Count > 0)
            {
                var people = (await _directory.GetByIdsAsync(user.TenantId, paid.Select(p => p.TeacherId).ToList(), cancellationToken)).ToDictionary(u => u.Id);
                foreach (var (teacherId, _, lines) in paid)
                {
                    var row = payments.First(p => p.TeacherId == teacherId);
                    await _log.PaymentAsync(PayrollAuditActions.PaymentPaid, row, people.GetValueOrDefault(teacherId)?.DisplayName, paidBefore[row.Id],
                        lines, request.Note, cancellationToken);
                }
                foreach (var (teacherId, net, lines) in paid)
                {
                    if (!people.TryGetValue(teacherId, out var teacher)) continue;
                    await _notifications.NotifyAsync(new[] { teacher }, new NotificationMessage(
                        "PAYROLL_PAID",
                        string.Format(PayrollMessages.NoticePaidTitle, request.Month, request.Year),
                        string.Format(PayrollMessages.NoticePaidBody, request.Month, request.Year, paidOn, MoneyFormat.Vnd(net))
                            + (lines.Count == 0 ? string.Empty
                                : string.Format(PayrollMessages.NoticePaidAdjustments, string.Join(PayrollMessages.AdjustmentsSeparator, lines))),
                        request.Year, request.Month, teacherId), cancellationToken);
                }
            }

            // The payments and their notifications are saved together.
            await _unitOfWork.CompleteAsync();
            return new PayrollActionResultDTO(paid.Count, skipped);
        }
    }
}
