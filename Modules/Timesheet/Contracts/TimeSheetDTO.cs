using Domain.Enums;

namespace Modules.Timesheet.Contracts
{
    public class TimeSheetDTO
    {
        public Guid Id { get; set; }

        public Guid ClassroomId { get; set; }

        public string Description { get; set; } = string.Empty;

        public string Classcode { get; set; } = string.Empty;
        public DateTime Date { get; set; }

        public int NumberOfStudent {  get; set; }

        public int Level { get; set; }

        /// <summary>Teacher who taught this session: the substitute when one was recorded, else the class's teacher.</summary>
        public Guid? TeacherId { get; set; }

        /// <summary>The class's own teacher, so the UI can tell a substitute session apart.</summary>
        public Guid? ClassTeacherId { get; set; }

        public decimal Allowance { get; set; }

        public decimal Salary { get; set; }

        public decimal TotalSalary {  get; set; }

        /// <summary>KPI factor of the class in the entry's month (1 when no KPI recorded).</summary>
        public decimal KpiFactor { get; set; } = 1.0m;

        /// <summary>Charity tax of this entry: (Salary * KpiFactor + Allowance) * 2%. Unrounded so entries sum to the monthly tax.</summary>
        public decimal Tax { get; set; }

        public List<TimesheetReviewDTO> Reviews { get; set; } = new List<TimesheetReviewDTO>();
    }
}
