using MediatR;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetTaxLockedMonths
{
    /// <summary>Months locked in Chốt công: what applies to them can no longer change.</summary>
    public class GetTaxLockedMonthsQuery : IRequest<List<TaxMonthDTO>>
    {
    }
}
