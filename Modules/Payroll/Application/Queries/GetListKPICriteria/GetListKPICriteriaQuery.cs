using MediatR;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetListKPICriteria
{
    public class GetListKPICriteriaQuery : IRequest<List<KPICriteriaDTO>>
    {
    }
}
