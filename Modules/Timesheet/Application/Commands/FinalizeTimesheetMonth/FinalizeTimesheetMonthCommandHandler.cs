using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using Domain.Repositories;
using MediatR;
using Modules.Approval.Contracts;
using Modules.Timesheet.Application.Messages;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Authorization;

namespace Modules.Timesheet.Application.Commands.FinalizeTimesheetMonth
{
    public class FinalizeTimesheetMonthCommandHandler : IRequestHandler<FinalizeTimesheetMonthCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IPermissionService _permissions;
        private readonly IApprovalRequests _approvals;
        private readonly TimesheetMonthFinalizer _finalizer;

        public FinalizeTimesheetMonthCommandHandler(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IPermissionService permissions, IApprovalRequests approvals, TimesheetMonthFinalizer finalizer)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _permissions = permissions;
            _approvals = approvals;
            _finalizer = finalizer;
        }

        public async Task<bool> Handle(FinalizeTimesheetMonthCommand request, CancellationToken cancellationToken)
        {
            var (teacherId, year, month) = (request.TeacherId, request.Year, request.Month);
            await _permissions.EnsureAsync(TimesheetAuthorizationCatalog.Finalize, TimesheetClosing.AdminOnly, cancellationToken);
            var user = await _currentUser.GetAsync(cancellationToken);

            // D7: while a request of the month is in the approval flow, only the flow finalizes it (Reopen cancels the flow).
            if (await _approvals.GetActiveAsync(TimesheetMonthApprovalProcess.Type, TimesheetMonthApprovalProcess.BusinessKey(teacherId, year, month), cancellationToken) != null)
            {
                throw new System.Data.DuplicateNameException(string.Format(TimesheetMessages.ApprovalActive, month, year));
            }

            await _finalizer.FinalizeAsync(user.TenantId, user.Username, teacherId, year, month, reason: null, cancellationToken);

            // The month's new state and its notifications are saved together.
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
