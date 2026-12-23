using Modules.Payroll.Contracts;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Queries.GetListTimesheet
{
    public class TimesheetResult
    {
        public string Month { get; set; } = string.Empty;

        public List<TimeSheetDTO> TimeSheet { get; set; } = new List<TimeSheetDTO>();

        public decimal AllowanceTotal {  get; set; }

        public decimal GrossTotal { get; set; }

        /// <summary>Tax withheld for the month: each teacher's monthly gross under their contract type's rule, summed.</summary>
        public decimal TaxforCharity { get; set; }

        /// <summary>How the tax was computed, e.g. "Cộng tác viên · 10% từ 2.000.000 ₫" (several when teachers differ).</summary>
        public string TaxLabel { get; set; } = string.Empty;

        public decimal NetTotal { get; set; }

        /// <summary>
        /// The month's approved or paid pay of the teachers shown (one per teacher), with bonuses, penalties and corrections
        /// and their reasons; empty while nobody's pay is approved.
        /// </summary>
        public List<PayrollPaymentSummary> Payments { get; set; } = new();

        /// <summary>
        /// The caller sees these sessions through a role held in some units only (D1-5): every amount is left out (0)
        /// and no payment is listed, because a teacher's month spans units and their pay is private.
        /// </summary>
        public bool AmountsHidden { get; set; }
    }
}
