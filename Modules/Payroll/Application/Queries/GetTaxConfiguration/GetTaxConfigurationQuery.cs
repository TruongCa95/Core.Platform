using MediatR;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetTaxConfiguration
{
    /// <summary>Contract types with all versions of their tax rule.</summary>
    public class GetTaxConfigurationQuery : IRequest<List<TaxContractTypeDTO>>
    {
    }
}
