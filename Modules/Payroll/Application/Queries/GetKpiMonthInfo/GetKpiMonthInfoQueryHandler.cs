using Domain.Repositories;
using MediatR;
using Modules.Payroll.Application.Services;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetKpiMonthInfo
{
    public class GetKpiMonthInfoQueryHandler : IRequestHandler<GetKpiMonthInfoQuery, KpiMonthInfoDTO>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPayrollTimesheetSource _timesheets;

        public GetKpiMonthInfoQueryHandler(IUnitOfWork unitOfWork, IPayrollTimesheetSource timesheets)
        {
            _unitOfWork = unitOfWork;
            _timesheets = timesheets;
        }

        public Task<KpiMonthInfoDTO> Handle(GetKpiMonthInfoQuery request, CancellationToken cancellationToken) =>
            KpiChangeRules.GetMonthInfoAsync(request.Year, request.Month, _timesheets, _unitOfWork, cancellationToken);
    }
}
