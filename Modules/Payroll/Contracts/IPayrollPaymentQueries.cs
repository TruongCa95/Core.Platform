using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>Payment state of a teacher's month, for modules that must not change approved pay.</summary>
    public interface IPayrollPaymentQueries
    {
        /// <summary>Approved or Paid; null while not approved.</summary>
        Task<PayrollPaymentStatus?> GetStatusAsync(Guid teacherId, int year, int month, CancellationToken cancellationToken = default);

        /// <summary>Teacher id → Approved or Paid, for every teacher whose pay of the month is approved.</summary>
        Task<IReadOnlyDictionary<Guid, PayrollPaymentStatus>> GetStatusesAsync(int year, int month, CancellationToken cancellationToken = default);

        /// <summary>
        /// The approved or paid pay of the given teachers in the given months, with their adjustments (bonuses, penalties,
        /// corrections), for the timesheet's month cards. Months not approved are absent.
        /// </summary>
        Task<IReadOnlyList<PayrollPaymentSummary>> GetSummariesAsync(
            IReadOnlyCollection<Guid> teacherIds, IReadOnlyCollection<(int Year, int Month)> months, CancellationToken cancellationToken = default);
    }
}
