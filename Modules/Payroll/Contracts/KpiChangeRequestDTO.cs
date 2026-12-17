using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>A requested KPI change of a class's month, as the KPI screen lists it.</summary>
    public class KpiChangeRequestDTO
    {
        public Guid Id { get; set; }
        public Guid ClassroomId { get; set; }
        public string ClassCode { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        /// <summary>The class's own teacher.</summary>
        public Guid? TeacherId { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public KiEnums? CurrentKPI { get; set; }
        public KiEnums RequestedKPI { get; set; }
        /// <summary>"Lý do đạt KPI", which is also the reason for the change.</summary>
        public string Note { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public KpiChangeRequestStatus Status { get; set; }
        public Guid? RequestedById { get; set; }
        public string RequestedBy { get; set; } = string.Empty;
        public DateTime RequestedAt { get; set; }
        public string ReviewedBy { get; set; } = string.Empty;
        public DateTime? ReviewedAt { get; set; }
        public string ReviewNote { get; set; } = string.Empty;
    }
}
