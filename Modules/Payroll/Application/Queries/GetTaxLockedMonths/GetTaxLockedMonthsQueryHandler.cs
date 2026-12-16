using Domain.Repositories;
using MediatR;
using Modules.Payroll.Contracts;
using static Modules.Payroll.Application.Services.TaxVersions;

namespace Modules.Payroll.Application.Queries.GetTaxLockedMonths
{
    public class GetTaxLockedMonthsQueryHandler : IRequestHandler<GetTaxLockedMonthsQuery, List<TaxMonthDTO>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPayrollTimesheetSource _timesheets;

        public GetTaxLockedMonthsQueryHandler(IUnitOfWork unitOfWork, IPayrollTimesheetSource timesheets)
        {
            _unitOfWork = unitOfWork;
            _timesheets = timesheets;
        }

        public async Task<List<TaxMonthDTO>> Handle(GetTaxLockedMonthsQuery request, CancellationToken cancellationToken)
        {
            var locked = await LockedMonthsAsync(_timesheets, cancellationToken);
            return locked.Select(ym => new TaxMonthDTO(ym / 100, ym % 100)).ToList();
        }
    }
}
