using Domain.Repositories;
using MediatR;
using Modules.Classroom.Contracts;
using Microsoft.EntityFrameworkCore;
using Modules.Payroll.Contracts;
using static Modules.Payroll.Application.Services.PayrollPayments;

namespace Modules.Payroll.Application.Queries.GetRevenueReport
{
    public class GetRevenueReportQueryHandler : IRequestHandler<GetRevenueReportQuery, RevenueReportDTO>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMonthlyPayrollCalculator _calculator;

        private readonly IClassroomQueries _classrooms;

        public GetRevenueReportQueryHandler(IUnitOfWork unitOfWork, IMonthlyPayrollCalculator calculator, IClassroomQueries classrooms)
        {
            _classrooms = classrooms;
            _unitOfWork = unitOfWork;
            _calculator = calculator;
        }

        public async Task<RevenueReportDTO> Handle(GetRevenueReportQuery request, CancellationToken cancellationToken)
        {
            var revenue = await _unitOfWork.RevenueEntries.GetAll()
                .Where(e => e.IsActive && e.Year == request.Year)
                .ToListAsync(cancellationToken);
            var payments = await _unitOfWork.PayrollPayments.GetAll()
                .Where(p => p.IsActive && p.Year == request.Year)
                .ToListAsync(cancellationToken);
            var live = await _calculator.ComputeAsync(request.Year, null, null, cancellationToken);

            // Cost per teacher and month: the frozen approved figure when there is one, else the live estimate.
            var approvedKeys = payments.Select(p => (p.TeacherId, p.Month)).ToHashSet();
            var costLines = payments
                .Select(p => (p.Month, Approved: true, Lines: ReadLines(p.LinesJson)))
                .Concat(live.Where(l => !approvedKeys.Contains((l.TeacherId, l.Month))).Select(l => (l.Month, Approved: false, l.Lines)))
                .SelectMany(x => x.Lines.Select(line => (x.Month, x.Approved, ClassroomId: (Guid?)line.ClassroomId, line.ClassCode, line.Gross)))
                // Bonuses, penalties and corrections belong to no class: they are a cost of the month "không gắn lớp",
                // so the month's cost is what is actually spent (gross moved by them, plus what went straight into net).
                .Concat(payments
                    .Select(p => (p.Month, Cost: AdjustmentCost(p)))
                    .Where(x => x.Cost != 0)
                    .Select(x => (x.Month, Approved: true, ClassroomId: (Guid?)null, ClassCode: string.Empty, Gross: x.Cost)))
                .ToList();

            var classIds = revenue.Where(e => e.ClassroomId.HasValue).Select(e => e.ClassroomId!.Value)
                .Concat(costLines.Where(c => c.ClassroomId.HasValue).Select(c => c.ClassroomId!.Value)).Distinct().ToList();
            var classes = classIds.Count == 0
                ? new Dictionary<Guid, (string Code, string Name)>()
                : (await _classrooms.GetByIdsAsync(classIds, cancellationToken))
                    .ToDictionary(c => c.Id, c => (Code: c.ClassCode, Name: c.ClassName));

            var months = Enumerable.Range(1, 12).Select(month =>
            {
                var monthRevenue = revenue.Where(e => e.Month == month).ToList();
                var monthCost = costLines.Where(c => c.Month == month).ToList();
                var approved = monthCost.Where(c => c.Approved).Sum(c => c.Gross);
                var pending = monthCost.Where(c => !c.Approved).Sum(c => c.Gross);
                var income = monthRevenue.Sum(e => e.Amount);

                var classRows = monthRevenue.Select(e => e.ClassroomId)
                    .Concat(monthCost.Select(c => c.ClassroomId))
                    .Distinct()
                    .Select(id =>
                    {
                        var cls = id is { } classId && classes.TryGetValue(classId, out var c) ? c : (Code: id == null ? string.Empty : "?", Name: id == null ? "Không gắn lớp" : string.Empty);
                        return new RevenueClassDTO(
                            id, cls.Code, cls.Name,
                            monthRevenue.Where(e => e.ClassroomId == id).Sum(e => e.Amount),
                            monthCost.Where(c => c.ClassroomId == id).Sum(c => c.Gross));
                    })
                    .OrderBy(r => r.ClassroomId == null).ThenBy(r => r.ClassCode)
                    .ToList();

                return new RevenueMonthDTO(month, income, approved, pending, approved + pending, income - approved - pending, classRows);
            }).ToList();

            return new RevenueReportDTO(
                request.Year, months, months.Sum(m => m.Revenue), months.Sum(m => m.PayrollCost), months.Sum(m => m.PayrollPending),
                months.Sum(m => m.Profit));
        }

        /// <summary>What a payment's adjustments add to the month's cost (negative for penalties and deductions).</summary>
        private static decimal AdjustmentCost(Domain.Entities.Payroll.PayrollPayment p)
        {
            var (gross, tax, net) = Final(p);
            return (gross - p.BaseGross) + (net - (gross - tax));
        }
    }
}
