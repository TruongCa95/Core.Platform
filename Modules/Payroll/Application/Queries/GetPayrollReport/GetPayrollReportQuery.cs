using MediatR;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetPayrollReport
{
    /// <summary>Every teacher's pay for the month with its Chốt công and payment status.</summary>
    public class GetPayrollReportQuery : IRequest<PayrollReportDTO>
    {
        public int Year { get; set; }
        public int Month { get; set; }
    }
}
