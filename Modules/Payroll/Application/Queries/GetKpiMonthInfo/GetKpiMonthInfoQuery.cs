using MediatR;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetKpiMonthInfo
{
    /// <summary>Which classes' KPI of the month can no longer change (the KPI screen disables their editing).</summary>
    public class GetKpiMonthInfoQuery : IRequest<KpiMonthInfoDTO>
    {
        public int Year { get; set; }
        public int Month { get; set; }
    }
}
