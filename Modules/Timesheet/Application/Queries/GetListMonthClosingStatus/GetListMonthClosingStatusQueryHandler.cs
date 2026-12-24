using Modules.Approval.Contracts;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using Domain.Repositories;
using MediatR;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Queries.GetListMonthClosingStatus
{
    public sealed class GetListMonthClosingStatusQueryHandler : IRequestHandler<GetListMonthClosingStatusQuery, List<MonthStatusDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IPermissionService _permissions;
        private readonly IApprovalRequests? _approvals;

        public GetListMonthClosingStatusQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IPermissionService permissions, IApprovalRequests? approvals = null)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _permissions = permissions;
            _approvals = approvals;
        }

        public async Task<List<MonthStatusDto>> Handle(GetListMonthClosingStatusQuery request, CancellationToken cancellationToken)
        {
            // The validator has already rejected an empty or malformed list.
            var months = request.ParseMonths() ?? throw new ArgumentException("Danh sách tháng không hợp lệ.");
            return await TimesheetClosing.BuildStatusesAsync(_unitOfWork, _currentUser, _permissions, months, cancellationToken, _approvals);
        }
    }
}
