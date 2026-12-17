using Domain.Enums;
using MediatR;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetListKpiChangeRequest
{
    /// <summary>KPI change requests of a month (newest first), optionally only those in one status.</summary>
    public class GetListKpiChangeRequestQuery : IRequest<List<KpiChangeRequestDTO>>
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public KpiChangeRequestStatus? Status { get; set; }
    }
}
