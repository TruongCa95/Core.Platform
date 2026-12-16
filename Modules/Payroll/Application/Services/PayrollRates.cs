using Domain.Enums;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Services
{
    /// <summary>Salary rates and KPI factors, read from Payroll's own tables.</summary>
    public sealed class PayrollRates : IPayrollRates, IPayrollPaymentQueries
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICalculationSalaryService _calculation;

        public PayrollRates(IUnitOfWork unitOfWork, ICalculationSalaryService calculation)
        {
            _unitOfWork = unitOfWork;
            _calculation = calculation;
        }

        public async Task<SessionRates> GetSessionRatesAsync(CancellationToken cancellationToken = default)
        {
            var rates = await _unitOfWork.Salaries.GetAll()
                .Where(s => s.IsActive)
                .Select(s => new SessionRate(s.Level, s.NumberOfStudent, s.Money))
                .ToListAsync(cancellationToken);
            return new SessionRates(rates);
        }

        public async Task<IReadOnlyDictionary<(Guid ClassroomId, int Year, int Month), decimal>> GetKpiFactorsAsync(
            IReadOnlyCollection<int> years, CancellationToken cancellationToken = default)
        {
            if (years.Count == 0) return new Dictionary<(Guid, int, int), decimal>();
            var kpis = await _unitOfWork.TeacherClassMonthlyKPIs.GetAll()
                .Where(k => k.IsActive && years.Contains(k.Year))
                .ToListAsync(cancellationToken);
            return kpis
                .GroupBy(k => (k.ClassroomId, k.Year, k.Month))
                .ToDictionary(g => g.Key, g => _calculation.CalculateKi(g.First().KPI));
        }

        public async Task<PayrollPaymentStatus?> GetStatusAsync(Guid teacherId, int year, int month, CancellationToken cancellationToken = default)
        {
            var payment = await _unitOfWork.PayrollPayments.GetAll()
                .FirstOrDefaultAsync(p => p.IsActive && p.TeacherId == teacherId && p.Year == year && p.Month == month, cancellationToken);
            return payment?.Status;
        }

        public async Task<IReadOnlyDictionary<Guid, PayrollPaymentStatus>> GetStatusesAsync(int year, int month, CancellationToken cancellationToken = default)
        {
            var payments = await _unitOfWork.PayrollPayments.GetAll()
                .Where(p => p.IsActive && p.Year == year && p.Month == month)
                .Select(p => new { p.TeacherId, p.Status })
                .ToListAsync(cancellationToken);
            return payments.GroupBy(p => p.TeacherId).ToDictionary(g => g.Key, g => g.First().Status);
        }
    }
}
