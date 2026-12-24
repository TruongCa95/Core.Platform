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
        /// <summary>
        /// Paid sessions dated in [<paramref name="fromDate"/>, <paramref name="toDate"/>), optionally of one teacher:
        /// only those the teacher confirmed as taught ("đã dạy xong").
        /// </summary>
        Task<IReadOnlyList<PayrollSession>> GetSessionsAsync(DateTime fromDate, DateTime toDate, Guid? teacherId = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Who taught each session dated in [<paramref name="fromDate"/>, <paramref name="toDate"/>), confirmed or not
        /// (one row per class and teacher). For "which classes did this teacher teach", not for pay.
        /// </summary>
        Task<IReadOnlyList<SessionTeacher>> GetSessionTeachersAsync(DateTime fromDate, DateTime toDate, CancellationToken cancellationToken = default);

        /// <summary>Each teacher's Chốt công status of the month (teachers without one are absent).</summary>
        Task<IReadOnlyDictionary<Guid, TimesheetSubmissionStatus>> GetClosingStatusesAsync(int year, int month, CancellationToken cancellationToken = default);

        /// <summary>Months locked in Chốt công as of now (what applies to them must not change).</summary>
        Task<IReadOnlyList<PayrollMonth>> GetLockedMonthsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Teachers whose month is in the approval flow (an active request of the Enforce flow): not ready for payroll approval whatever their
        /// closing status says. The default (no flow) holds nobody, so every other implementer behaves as before.
        /// </summary>
        Task<IReadOnlySet<Guid>> GetApprovalHoldsAsync(int year, int month, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlySet<Guid>>(new HashSet<Guid>());
    }
}
