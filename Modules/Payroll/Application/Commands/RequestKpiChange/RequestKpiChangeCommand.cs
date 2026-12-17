using Domain.Enums;
using MediatR;

namespace Modules.Payroll.Application.Commands.RequestKpiChange
{
    /// <summary>Asks for a class's KPI of one month to change; it takes effect only once someone approves it.</summary>
    public class RequestKpiChangeCommand : IRequest<Guid>
    {
        public Guid ClassroomId { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public KiEnums KPI { get; set; }
        /// <summary>"Lý do đạt KPI": stored with the KPI once approved, and the reason the approver reads. Required.</summary>
        public string Note { get; set; } = string.Empty;
    }
}
