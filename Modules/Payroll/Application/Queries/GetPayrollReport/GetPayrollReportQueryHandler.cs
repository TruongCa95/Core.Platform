using BuildingBlocks.Identity;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Payroll.Contracts;
using static Modules.Payroll.Application.Services.PayrollPayments;

namespace Modules.Payroll.Application.Queries.GetPayrollReport
{
    public class GetPayrollReportQueryHandler : IRequestHandler<GetPayrollReportQuery, PayrollReportDTO>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMonthlyPayrollCalculator _calculator;
        private readonly IUserDirectory _directory;
        private readonly ICurrentUserService _currentUser;
        private readonly IPayrollTimesheetSource _timesheets;

        public GetPayrollReportQueryHandler(
            IUnitOfWork unitOfWork, IMonthlyPayrollCalculator calculator, IUserDirectory directory, ICurrentUserService currentUser,
            IPayrollTimesheetSource timesheets)
        {
            _timesheets = timesheets;
            _unitOfWork = unitOfWork;
            _calculator = calculator;
            _directory = directory;
            _currentUser = currentUser;
        }

        public async Task<PayrollReportDTO> Handle(GetPayrollReportQuery request, CancellationToken cancellationToken)
        {
            var live = (await _calculator.ComputeAsync(request.Year, request.Month, null, cancellationToken)).ToDictionary(p => p.TeacherId);
            var payments = (await _unitOfWork.PayrollPayments.GetAll()
                    .Where(p => p.IsActive && p.Year == request.Year && p.Month == request.Month)
                    .ToListAsync(cancellationToken))
                .ToDictionary(p => p.TeacherId);
            var closing = await _timesheets.GetClosingStatusesAsync(request.Year, request.Month, cancellationToken);

            // Teachers who taught that month, and those already approved (their timesheets may have changed since).
            var teacherIds = live.Keys.Union(payments.Keys).ToList();
            var user = await _currentUser.GetAsync(cancellationToken);
            var people = teacherIds.Count == 0
                ? new Dictionary<Guid, DirectoryUser>()
                : (await _directory.GetByIdsAsync(user.TenantId, teacherIds, cancellationToken)).ToDictionary(u => u.Id);

            var rows = teacherIds.Select(id =>
            {
                people.TryGetValue(id, out var person);
                live.TryGetValue(id, out var computed);
                var status = closing.TryGetValue(id, out var s) ? s : (TimesheetSubmissionStatus?)null;
                var name = person?.DisplayName ?? "(Không tìm thấy tài khoản)";
                var email = person?.Email ?? string.Empty;

                if (payments.TryGetValue(id, out var payment))
                {
                    var liveNet = computed?.Net ?? 0;
                    return new PayrollReportRowDTO(
                        id, name, email, status?.ToString(), payment.Sessions, payment.Gross, payment.Tax, payment.Net, payment.TaxLabel,
                        ReadLines(payment.LinesJson), ToInfo(payment), false, liveNet != payment.Net ? liveNet : null);
                }

                return new PayrollReportRowDTO(
                    id, name, email, status?.ToString(), computed!.Sessions, computed.Gross, computed.Tax, computed.Net, computed.TaxLabel,
                    computed.Lines, null, status == TimesheetSubmissionStatus.Finalized, null);
            })
            .OrderBy(r => r.TeacherName)
            .ToList();

            return new PayrollReportDTO(
                request.Year, request.Month, rows, rows.Sum(r => r.Gross), rows.Sum(r => r.Tax), rows.Sum(r => r.Net),
                rows.Count(r => r.Payment == null),
                rows.Count(r => r.Payment?.Status == nameof(PayrollPaymentStatus.Approved)),
                rows.Count(r => r.Payment?.Status == nameof(PayrollPaymentStatus.Paid)));
        }
    }
}
