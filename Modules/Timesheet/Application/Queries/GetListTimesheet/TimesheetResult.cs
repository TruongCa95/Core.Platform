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
    }
}
