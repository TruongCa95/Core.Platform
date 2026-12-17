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

        /// <summary>This entry's share of its teacher's monthly tax (by gross). Unrounded so entries sum to the monthly tax.</summary>
        public decimal Tax { get; set; }

        /// <summary>The teacher confirmed the session as taught ("đã dạy xong"); only such sessions are paid.</summary>
        public bool IsCompleted { get; set; }

        /// <summary>When it was confirmed (UTC), if it was.</summary>
        public DateTime? CompletedAt { get; set; }

        public List<TimesheetReviewDTO> Reviews { get; set; } = new List<TimesheetReviewDTO>();
    }
}
