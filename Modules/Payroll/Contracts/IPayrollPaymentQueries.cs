using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>Payment state of a teacher's month, for modules that must not change approved pay.</summary>
    public interface IPayrollPaymentQueries
    {
        /// <summary>Approved or Paid; null while not approved.</summary>
        Task<PayrollPaymentStatus?> GetStatusAsync(Guid teacherId, int year, int month, CancellationToken cancellationToken = default);
    }
}
