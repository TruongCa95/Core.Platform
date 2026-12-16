using MediatR;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetListRevenueEntry
{
    public class GetListRevenueEntryQuery : IRequest<List<RevenueEntryDTO>>
    {
        public int Year { get; set; }
        public int? Month { get; set; }
    }
}
