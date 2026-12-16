using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    public interface IMonthlyPayrollCalculator
    {
        /// <summary>
        /// Every teacher's pay for the month (or for each month of the year when <paramref name="month"/> is null),
        /// optionally for one teacher only. Sessions without a teacher are left out.
        /// </summary>
        Task<IReadOnlyList<TeacherMonthPayroll>> ComputeAsync(int year, int? month, Guid? teacherId = null, CancellationToken cancellationToken = default);
    }
}
