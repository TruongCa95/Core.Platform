using MediatR;

namespace Modules.Payroll.Application.Commands.ApproveKpiChange
{
    /// <summary>Approves a pending KPI change, which then becomes the class's KPI for the month.</summary>
    public class ApproveKpiChangeCommand : IRequest<bool>
    {
        public Guid Id { get; set; }
        public string Note { get; set; } = string.Empty;
    }
}
