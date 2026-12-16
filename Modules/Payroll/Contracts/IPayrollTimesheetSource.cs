using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>
    /// What payroll needs from timesheets. Payroll owns this port and Timesheet implements it (Timesheet already
    /// depends on Payroll, so Payroll cannot depend on Timesheet). When Payroll runs as its own service, an HTTP client
    /// to the Timesheet API implements it instead and payroll's code stays as it is.
    /// </summary>
    public interface IPayrollTimesheetSource
    {
        /// <summary>Sessions dated in [<paramref name="fromDate"/>, <paramref name="toDate"/>), optionally of one teacher.</summary>
        Task<IReadOnlyList<PayrollSession>> GetSessionsAsync(DateTime fromDate, DateTime toDate, Guid? teacherId = null, CancellationToken cancellationToken = default);

        /// <summary>Each teacher's Chốt công status of the month (teachers without one are absent).</summary>
        Task<IReadOnlyDictionary<Guid, TimesheetSubmissionStatus>> GetClosingStatusesAsync(int year, int month, CancellationToken cancellationToken = default);

        /// <summary>Months locked in Chốt công as of now (what applies to them must not change).</summary>
        Task<IReadOnlyList<PayrollMonth>> GetLockedMonthsAsync(CancellationToken cancellationToken = default);
    }
}
