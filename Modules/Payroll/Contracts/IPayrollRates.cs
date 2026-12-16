using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>Payroll's rates for other modules (the Chấm công page shows pay with the same arithmetic as payroll).</summary>
    public interface IPayrollRates
    {
        Task<SessionRates> GetSessionRatesAsync(CancellationToken cancellationToken = default);

        /// <summary>KPI factor of each class and month that has a KPI in the given years (1.0 when absent).</summary>
        Task<IReadOnlyDictionary<(Guid ClassroomId, int Year, int Month), decimal>> GetKpiFactorsAsync(
            IReadOnlyCollection<int> years, CancellationToken cancellationToken = default);
    }
}
