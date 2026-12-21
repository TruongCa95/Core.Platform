using MediatR;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Commands.ApprovePayroll
{
    /// <summary>
    /// Approves the month's pay of the given teachers for payment. Only months finalized in Chốt công can be approved;
    /// the amounts are frozen as computed now. Teachers that cannot be approved are skipped with the reason.
    /// </summary>
    public class ApprovePayrollCommand : IRequest<PayrollActionResultDTO>
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public List<Guid> TeacherIds { get; set; } = new();
        public string? Note { get; set; }
        /// <summary>Bonuses or penalties for some of the teachers, each into gross (taxed) or net.</summary>
        public List<PayrollAdjustmentInput> Adjustments { get; set; } = new();
    }
}
