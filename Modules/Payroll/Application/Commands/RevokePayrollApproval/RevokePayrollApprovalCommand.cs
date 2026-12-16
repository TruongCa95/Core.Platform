using MediatR;

namespace Modules.Payroll.Application.Commands.RevokePayrollApproval
{
    /// <summary>Withdraws an approval that has not been paid: the month goes back to waiting for approval, computed live.</summary>
    public class RevokePayrollApprovalCommand : IRequest<bool>
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public Guid TeacherId { get; set; }
    }
}
