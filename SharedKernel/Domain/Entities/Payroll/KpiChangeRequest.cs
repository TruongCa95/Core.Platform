using Domain.Enums;

namespace Domain.Entities.Payroll
{
    /// <summary>
    /// A requested change of a class's KPI for one month, with the reason. It takes effect (in
    /// <see cref="TimeSheet.TeacherClassMonthlyKPI"/>, which timesheets and payroll read) only once approved.
    /// </summary>
    public class KpiChangeRequest : BaseEntity
    {
        public Guid ClassroomId { get; set; }

        public int Year { get; set; }

        public int Month { get; set; }

        /// <summary>The KPI in force when the request was made; null when the month had none yet (B by default).</summary>
        public KiEnums? CurrentKPI { get; set; }

        public KiEnums RequestedKPI { get; set; }

        /// <summary>"Lý do đạt KPI", stored with the KPI once approved.</summary>
        public string Note { get; set; } = string.Empty;

        /// <summary>Why the KPI should change. The screen takes it from the KPI's own reason (the same text as <see cref="Note"/>).</summary>
        public string Reason { get; set; } = string.Empty;

        public KpiChangeRequestStatus Status { get; set; } = KpiChangeRequestStatus.Pending;

        public Guid? RequestedById { get; set; }

        public string RequestedBy { get; set; } = string.Empty;

        public DateTime RequestedAt { get; set; }

        public Guid? ReviewedById { get; set; }

        public string ReviewedBy { get; set; } = string.Empty;

        public DateTime? ReviewedAt { get; set; }

        /// <summary>The approver's comment; required when rejecting.</summary>
        public string ReviewNote { get; set; } = string.Empty;
    }
}
