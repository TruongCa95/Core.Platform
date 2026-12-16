using MediatR;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetRevenueReport
{
    /// <summary>Revenue against payroll cost for each month of the year, with a breakdown per class.</summary>
    public class GetRevenueReportQuery : IRequest<RevenueReportDTO>
    {
        public int Year { get; set; }
    }
}
