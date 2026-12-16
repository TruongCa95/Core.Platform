using MediatR;

namespace Modules.Payroll.Application.Commands.UndoPayrollPaid
{
    /// <summary>Takes back a "paid" mark made by mistake: the pay is approved again, waiting to be paid.</summary>
    public class UndoPayrollPaidCommand : IRequest<bool>
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public Guid TeacherId { get; set; }
    }
}
