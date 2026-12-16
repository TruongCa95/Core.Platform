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

        public GetMonthClosingStatusQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IPermissionService permissions)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _permissions = permissions;
        }

        public Task<MonthStatusDto> Handle(GetMonthClosingStatusQuery request, CancellationToken cancellationToken) =>
            TimesheetClosing.BuildStatusAsync(_unitOfWork, _currentUser, _permissions, request.Year, request.Month, cancellationToken);
    }
}
