using MediatR;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetListKPIScale
{
    public class GetListKPIScaleQuery : IRequest<List<KPIScaleDTO>>
    {
    }
}
