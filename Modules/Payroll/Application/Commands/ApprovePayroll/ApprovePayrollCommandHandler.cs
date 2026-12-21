using BuildingBlocks.Identity;
using BuildingBlocks.Notifications;
using Domain.Entities.Payroll;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Payroll.Authorization;
using Modules.Payroll.Contracts;
using Modules.Payroll.Application.Services;
using static Modules.Payroll.Application.Services.PayrollPayments;

namespace Modules.Payroll.Application.Commands.ApprovePayroll
{
    public class ApprovePayrollCommandHandler : IRequestHandler<ApprovePayrollCommand, PayrollActionResultDTO>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMonthlyPayrollCalculator _calculator;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly INotificationService _notifications;
        private readonly IPayrollTimesheetSource _timesheets;
        private readonly ITaxService _tax;

        public ApprovePayrollCommandHandler(
            IUnitOfWork unitOfWork, IMonthlyPayrollCalculator calculator, ICurrentUserService currentUser, IUserDirectory directory,
            INotificationService notifications, IPayrollTimesheetSource timesheets, ITaxService tax)
        {
            _tax = tax;
            _timesheets = timesheets;
            _unitOfWork = unitOfWork;
            _calculator = calculator;
            _currentUser = currentUser;
            _directory = directory;
            _notifications = notifications;
        }

        public async Task<PayrollActionResultDTO> Handle(ApprovePayrollCommand request, CancellationToken cancellationToken)
        {
            var ids = request.TeacherIds.Distinct().ToList();

            var user = await _currentUser.GetAsync(cancellationToken);
            var live = (await _calculator.ComputeAsync(request.Year, request.Month, null, cancellationToken)).ToDictionary(p => p.TeacherId);
            var approved = await _unitOfWork.PayrollPayments.GetAll()
                .Where(p => p.IsActive && p.Year == request.Year && p.Month == request.Month && ids.Contains(p.TeacherId))
                .Select(p => p.TeacherId)
                .ToListAsync(cancellationToken);
            var closing = await _timesheets.GetClosingStatusesAsync(request.Year, request.Month, cancellationToken);
            var ready = closing.Where(c => IsReadyForApproval(c.Value)).Select(c => c.Key).ToHashSet();

            // The tax plans are needed only to tax again a gross moved by a bonus or penalty.
            var adjustmentsOf = request.Adjustments.GroupBy(a => a.TeacherId).ToDictionary(g => g.Key, g => g.ToList());
            var plans = await _tax.ResolveAsync(
                adjustmentsOf.Keys.Select(t => ((Guid?)t, request.Year, request.Month)), cancellationToken);

            var skipped = new List<PayrollSkippedDTO>();
            var done = 0;
            var now = DateTime.UtcNow;
            foreach (var id in ids)
            {
                if (approved.Contains(id)) { skipped.Add(new(id, "Đã được duyệt trước đó.")); continue; }
                if (!ready.Contains(id)) { skipped.Add(new(id, "Giáo viên chưa submit bảng công tháng này.")); continue; }
                if (!live.TryGetValue(id, out var pay)) { skipped.Add(new(id, "Không có buổi dạy nào trong tháng.")); continue; }

                var adjustments = adjustmentsOf.GetValueOrDefault(id) ?? new List<PayrollAdjustmentInput>();
                var plan = plans.TryGetValue((id, request.Year, request.Month), out var found) ? found : TaxPlan.Fallback;
                var (gross, tax, net) = PayrollAdjustments.Apply(pay.Gross, pay.Tax, 0, plan, PayrollAdjustments.Of(adjustments));
                if (net < 0) { skipped.Add(new(id, PayrollAdjustments.NegativeNetMessage)); continue; }

                var payment = new PayrollPayment
                {
                    TeacherId = id, Year = request.Year, Month = request.Month, Status = PayrollPaymentStatus.Approved,
                    Sessions = pay.Sessions, Gross = gross, Tax = tax, Net = net, TaxLabel = pay.TaxLabel,
                    BaseGross = pay.Gross, BaseTax = pay.Tax,
                    LinesJson = WriteLines(pay.Lines),
                    ApprovedById = user.UserId, ApprovedBy = user.Username, ApprovedAt = now, ApprovalNote = request.Note?.Trim() ?? string.Empty,
                    CreatedBy = user.Username, UpdatedBy = user.Username, CreatedDate = now, UpdatedDate = now,
                };
                await _unitOfWork.PayrollPayments.AddAsync(payment);
                foreach (var a in adjustments)
                {
                    await _unitOfWork.PayrollAdjustments.AddAsync(PayrollAdjustments.ToRow(a, payment, PayrollAdjustmentStage.Approval, user.Username, now));
                }
                done++;
            }

            if (done > 0)
            {
                // Accounting is told there is pay waiting to be paid out.
                var payers = await _directory.GetByPermissionAsync(user.TenantId, PayrollAuthorizationCatalog.PaymentMarkPaid, includeAdministrators: true, cancellationToken);
                await _notifications.NotifyAsync(payers, new NotificationMessage(
                    "PAYROLL_APPROVED",
                    $"Đã duyệt lương tháng {request.Month}/{request.Year} cho {done} giáo viên",
                    $"{user.Username} đã duyệt thanh toán lương tháng {request.Month}/{request.Year} cho {done} giáo viên. Vui lòng thanh toán và đánh dấu \"Đã thanh toán\" trong Báo cáo lương.",
                    request.Year, request.Month), cancellationToken);
            }

            // The approvals and their notifications are saved together.
            await _unitOfWork.CompleteAsync();
            return new PayrollActionResultDTO(done, skipped);
        }
    }
}
