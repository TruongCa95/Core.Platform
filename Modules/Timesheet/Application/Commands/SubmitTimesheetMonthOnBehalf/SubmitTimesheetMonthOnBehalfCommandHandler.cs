using BuildingBlocks.Identity;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Modules.Approval.Contracts;
using Modules.Timesheet.Application.Messages;
using Modules.Timesheet.Application.Services;

namespace Modules.Timesheet.Application.Commands.SubmitTimesheetMonthOnBehalf
{
    public sealed class SubmitTimesheetMonthOnBehalfCommandHandler : IRequestHandler<SubmitTimesheetMonthOnBehalfCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly IApprovalRequests _approvals;
        private readonly TimesheetApprovalUnits _units;
        private readonly TimesheetAuditLog _log;

        public SubmitTimesheetMonthOnBehalfCommandHandler(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IUserDirectory directory, IApprovalRequests approvals, TimesheetApprovalUnits units, TimesheetAuditLog log)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _directory = directory;
            _approvals = approvals;
            _units = units;
            _log = log;
        }

        public async Task<bool> Handle(SubmitTimesheetMonthOnBehalfCommand request, CancellationToken cancellationToken)
        {
            var (teacherId, year, month) = (request.TeacherId, request.Year, request.Month);
            var user = await _currentUser.GetAsync(cancellationToken);
            if (user.UserId is not Guid actorId) throw new ArgumentException(TimesheetMessages.TeacherAccountUnknown);

            // Only the approval flow submits on behalf; with the flow off there is nothing to do (409).
            var involved = await _units.ResolveAsync(teacherId, year, month, null, cancellationToken);
            var mode = await _approvals.GetModeAsync(TimesheetMonthApprovalProcess.Type, involved.Select(u => u.OrgUnitId).ToList(), year, month, cancellationToken);
            if (mode != ApprovalMode.Enforce) throw new System.Data.DuplicateNameException(string.Format(TimesheetMessages.ApprovalFlowNotEnabled, month, year));

            // The adapter applies the closing-date, status and unit-scope rules; the engine applies the policy (allowed, reason, note).
            await _approvals.StartAsync(new ApprovalSubmitContext(
                TimesheetMonthApprovalProcess.Type, actorId, teacherId, year, month, OnBehalf: true, request.ReasonCode, request.Note), "ts:" + Guid.NewGuid().ToString("N"), cancellationToken);

            var submission = await TimesheetClosing.FindSubmissionAsync(_unitOfWork, teacherId, year, month, cancellationToken);
            var statusBefore = await TimesheetClosing.StageSubmittedAsync(_unitOfWork, teacherId, year, month, submission, user.Username, cancellationToken);
            var teacher = await _directory.FindByIdAsync(user.TenantId, teacherId, cancellationToken);
            await _log.SubmissionAsync(teacherId, teacher?.DisplayName, year, month, statusBefore, TimesheetSubmissionStatus.Submitted, cancellationToken,
                string.Format(TimesheetMessages.AuditOnBehalf, teacher?.DisplayName ?? TimesheetMessages.AuditUnknownTeacher, $"{month}/{year}", user.Username));

            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
