using MediatR;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Commands.MarkPayrollPaid
{
    /// <summary>Marks the approved pay of the given teachers as paid out; the others are skipped with the reason.</summary>
    public class MarkPayrollPaidCommand : IRequest<PayrollActionResultDTO>
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public List<Guid> TeacherIds { get; set; } = new();
        /// <summary>The day the money was paid out; today when omitted.</summary>
        public DateTime? PaidOn { get; set; }
        public string? Note { get; set; }
        /// <summary>Corrections (or bonuses) for some of the teachers, each into gross (taxed) or net, on top of the approved pay.</summary>
        public List<PayrollAdjustmentInput> Adjustments { get; set; } = new();
    }
}
