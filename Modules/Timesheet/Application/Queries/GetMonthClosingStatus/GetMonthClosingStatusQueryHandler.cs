using Modules.Approval.Contracts;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using Domain.Repositories;
using MediatR;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Queries.GetMonthClosingStatus
{
    public class GetMonthClosingStatusQueryHandler : IRequestHandler<GetMonthClosingStatusQuery, MonthStatusDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IPermissionService _permissions;
        private readonly IApprovalRequests? _approvals;

        public GetMonthClosingStatusQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IPermissionService permissions, IApprovalRequests? approvals = null)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _permissions = permissions;
            _approvals = approvals;
        }

        public Task<MonthStatusDto> Handle(GetMonthClosingStatusQuery request, CancellationToken cancellationToken) =>
            TimesheetClosing.BuildStatusAsync(_unitOfWork, _currentUser, _permissions, request.Year, request.Month, cancellationToken, _approvals);
    }
}
