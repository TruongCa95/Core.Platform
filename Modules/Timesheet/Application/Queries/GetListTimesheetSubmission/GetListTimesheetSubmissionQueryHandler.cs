using BuildingBlocks.Helpers;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Timesheet.Application.Services;
using Modules.Timesheet.Application.Validators;
using Modules.Timesheet.Authorization;
using Modules.Payroll.Contracts;
using Modules.Timesheet.Contracts;

namespace Modules.Timesheet.Application.Queries.GetListTimesheetSubmission
{
    public class GetListTimesheetSubmissionQueryHandler : IRequestHandler<GetListTimesheetSubmissionQuery, List<SubmissionRowDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly IPermissionService _permissions;
        private readonly IPayrollPaymentQueries _payments;

        public GetListTimesheetSubmissionQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IUserDirectory directory, IPermissionService permissions,
            IPayrollPaymentQueries payments)
        {
            _payments = payments;
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _directory = directory;
            _permissions = permissions;
        }

        public async Task<List<SubmissionRowDto>> Handle(GetListTimesheetSubmissionQuery request, CancellationToken cancellationToken)
        {
            await _permissions.EnsureAsync(TimesheetAuthorizationCatalog.SubmissionView, TimesheetClosing.AdminOnly, cancellationToken);
            var user = await _currentUser.GetAsync(cancellationToken);

            // Whoever the matrix lets submit their own month is listed here (no role name decides it).
            var teachers = await _directory.GetByPermissionAsync(user.TenantId, TimesheetAuthorizationCatalog.Submit, includeAdministrators: false, cancellationToken);
            var submissions = await _unitOfWork.TimesheetSubmissions.GetAll()
                .Where(s => s.Year == request.Year && s.Month == request.Month)
                .ToListAsync(cancellationToken);
            var payments = await _payments.GetStatusesAsync(request.Year, request.Month, cancellationToken);

            return teachers
                .OrderBy(t => t.DisplayName)
                .Select(t =>
                {
                    var s = submissions.FirstOrDefault(x => x.TeacherId == t.Id);
                    return new SubmissionRowDto(t.Id, t.DisplayName, t.Email, s?.Status.ToString(), s?.SubmittedAt.AsUtc(), s?.FinalizedAt.AsUtc(), s?.ResolvedBy ?? string.Empty,
                        payments.TryGetValue(t.Id, out var paid) ? paid.ToString() : null);
                })
                .ToList();
        }
    }
}
