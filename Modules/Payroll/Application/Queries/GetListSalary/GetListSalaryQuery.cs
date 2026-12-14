using MediatR;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetListSalary
{
    public class GetListSalaryQuery : IRequest<List<SalaryDTO>>
    {
    }
}
