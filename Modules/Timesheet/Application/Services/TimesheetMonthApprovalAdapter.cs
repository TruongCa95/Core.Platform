using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Helpers;
using BuildingBlocks.Identity;
using BuildingBlocks.Models;
using Domain.Enums;
using Domain.Repositories;
using Modules.Approval.Contracts;
using Modules.Organization.Contracts;
using Modules.Payroll.Contracts;
using Modules.Timesheet.Application.Messages;
using Modules.Timesheet.Authorization;

namespace Modules.Timesheet.Application.Services
{
    /// <summary>
    /// What the approval engine does to a teacher's month (Approval Management V1). Every method that changes something only
    /// stages it; the engine and the handler share one <c>CompleteAsync</c>. A month is finalized only here, through the same
    /// <see cref="TimesheetMonthFinalizer"/> as the legacy Finalize command, after proving every level approved.
    /// </summary>
    public sealed class TimesheetMonthApprovalAdapter : IApprovalBusinessAdapter
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IUserDirectory _directory;
        private readonly IPermissionService _permissions;
        private readonly IEmployeeAssignmentSource _employees;
        private readonly IPayrollPaymentQueries _payments;
        private readonly TimesheetApprovalUnits _units;
        private readonly TimesheetMonthFinalizer _finalizer;
        private readonly TimesheetAuditLog _log;

        public TimesheetMonthApprovalAdapter(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IUserDirectory directory, IPermissionService permissions, IEmployeeAssignmentSource employees,
            IPayrollPaymentQueries payments, TimesheetApprovalUnits units, TimesheetMonthFinalizer finalizer, TimesheetAuditLog log)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _directory = directory;
            _permissions = permissions;
            _employees = employees;
            _payments = payments;
            _units = units;
            _finalizer = finalizer;
            _log = log;
        }

        public string ProcessType => TimesheetMonthApprovalProcess.Type;

        public async Task<ApprovalSubject> ValidateSubmissionAsync(ApprovalSubmitContext context, CancellationToken cancellationToken = default)
        {
            var (year, month) = (context.Year, context.Month);
            if (!CalendarMonth.IsValid(year, month)) throw new ArgumentException("Tháng hoặc năm không hợp lệ.");
            var teacherId = context.SubjectUserId ?? context.ActorUserId;
            if (context.OnBehalf == (teacherId == context.ActorUserId))
            {
                // A proxy must name somebody else; a self-submit cannot name anybody else.
                throw new ArgumentException(context.OnBehalf ? TimesheetMessages.ApprovalOnBehalfSelf : TimesheetMessages.ApprovalSubjectMissing);
            }

            var period = await TimesheetClosing.FindPeriodAsync(_unitOfWork, year, month, cancellationToken);
            var submission = await TimesheetClosing.FindSubmissionAsync(_unitOfWork, teacherId, year, month, cancellationToken);
            if (!TimesheetLockRules.CanSubmit(period?.LockAt != null, submission?.Status))
            {
                throw new ArgumentException(string.Format(
                    submission != null && submission.Status != TimesheetSubmissionStatus.Reopened
                        ? TimesheetMessages.MonthAlreadySubmitted : TimesheetMessages.ClosingDateNotSet, month, year));
            }
            // D6: a proxy acts only after the closing date has passed.
            if (context.OnBehalf && period?.IsLocked(DateTime.UtcNow) != true)
            {
                throw new ArgumentException(string.Format(TimesheetMessages.ApprovalOnBehalfBeforeClosing, month, year));
            }

            var sessions = await _units.GetSessionsAsync(teacherId, year, month, cancellationToken);
            var units = await _units.ResolveAsync(teacherId, year, month, sessions, cancellationToken);
            if (context.OnBehalf)
            {
                // D4: the proxy permission must reach every involved unit (an unresolved month needs a tenant-wide holder).
                var scope = await _permissions.GetScopeAsync(TimesheetAuthorizationCatalog.SubmitOnBehalf, cancellationToken);
                if (!scope.IsAll && (units.Count == 0 || units.Any(u => !scope.Includes(u.OrgUnitId))))
                {
                    throw new OperationNotAllowedException(string.Format(TimesheetMessages.ApprovalOnBehalfUnitsOutOfScope, month, year));
                }
            }
            return await BuildSubjectAsync(teacherId, year, month, units, cancellationToken);
        }

        /// <summary>The subject of a teacher's month; used by the engine path and by Shadow mode.</summary>
        public async Task<ApprovalSubject> BuildSubjectAsync(Guid teacherId, int year, int month, IReadOnlyList<ApprovalUnitRef> units, CancellationToken cancellationToken)
        {
            var tenantId = (await _currentUser.GetAsync(cancellationToken)).TenantId;
            var teacher = await _directory.FindByIdAsync(tenantId, teacherId, cancellationToken);
            var employee = await _employees.FindByUserAsync(teacherId, cancellationToken);
            return new ApprovalSubject(
                TimesheetMonthApprovalProcess.BusinessKey(teacherId, year, month), teacherId, employee?.Id,
                teacher?.DisplayName ?? TimesheetMessages.AuditUnknownTeacher, year, month, units);
        }

        public async Task<ApprovalSnapshot> BuildSafeSnapshotAsync(ApprovalSubject subject, CancellationToken cancellationToken = default)
        {
            var teacherId = TeacherOf(subject);
            var sessions = await _units.GetSessionsAsync(teacherId, subject.Year, subject.Month, cancellationToken);
            // Counts only: never pay, rates or KPI factors.
            var counts = new Dictionary<string, int>
            {
                [TimesheetMessages.ApprovalSnapshotConfirmed] = sessions.Count(s => s.Confirmed),
                [TimesheetMessages.ApprovalSnapshotUnconfirmed] = sessions.Count(s => !s.Confirmed),
                [TimesheetMessages.ApprovalSnapshotClasses] = sessions.Select(s => s.ClassroomId).Distinct().Count()
            };
            return new ApprovalSnapshot(
                string.Format(TimesheetMessages.ApprovalSnapshotTitle, subject.DisplayName, subject.Month, subject.Year), counts, TimesheetApprovalUnits.Revision(sessions));
        }

        public async Task<bool> AuthorizeViewAsync(ApprovalSubject subject, CancellationToken cancellationToken = default)
        {
            var me = (await _currentUser.GetAsync(cancellationToken)).UserId;
            return (me != null && me == subject.SubjectUserId) || await _permissions.HasAsync(TimesheetAuthorizationCatalog.SubmissionView, cancellationToken);
        }

        public async Task<ApprovalApplyCheck> ValidateBeforeCompletionAsync(ApprovalSubject subject, string revision, CancellationToken cancellationToken = default)
        {
            var teacherId = TeacherOf(subject);
            var (year, month) = (subject.Year, subject.Month);
            var submission = await TimesheetClosing.FindSubmissionAsync(_unitOfWork, teacherId, year, month, cancellationToken);
            if (submission?.Status != TimesheetSubmissionStatus.Submitted) return ApprovalApplyCheck.Refused(TimesheetMessages.ApprovalNotSubmitted);
            if (await _payments.GetStatusAsync(teacherId, year, month, cancellationToken) != null) return ApprovalApplyCheck.Refused(TimesheetMessages.ApprovalPaymentExists);
            if ((await TimesheetClosing.FindPeriodAsync(_unitOfWork, year, month, cancellationToken))?.LockAt == null)
            {
                return ApprovalApplyCheck.Refused(string.Format(TimesheetMessages.ClosingDateNotSet, month, year));
            }
            var sessions = await _units.GetSessionsAsync(teacherId, year, month, cancellationToken);
            return TimesheetApprovalUnits.Revision(sessions) == revision ? ApprovalApplyCheck.Ok : ApprovalApplyCheck.Refused(TimesheetMessages.ApprovalRevisionChanged);
        }

        public async Task HandleApprovedAsync(ApprovalOutcome outcome, CancellationToken cancellationToken = default)
        {
            // D10: only a completed flow finalizes. The engine says so; the adapter does not take its word for the process or the key.
            if (outcome.ProcessType != ProcessType || !outcome.AllLevelsApproved) throw new InvalidOperationException(TimesheetMessages.ApprovalIncomplete);
            var teacherId = TeacherOf(outcome.Subject);
            if (outcome.Subject.BusinessKey != TimesheetMonthApprovalProcess.BusinessKey(teacherId, outcome.Subject.Year, outcome.Subject.Month))
            {
                throw new InvalidOperationException(TimesheetMessages.ApprovalIncomplete);
            }
            var user = await _currentUser.GetAsync(cancellationToken);
            await _finalizer.FinalizeAsync(user.TenantId, user.Username, teacherId, outcome.Subject.Year, outcome.Subject.Month, TimesheetMessages.ApprovalFinalizeReason, cancellationToken);
        }

        public async Task HandleRejectedAsync(ApprovalOutcome outcome, CancellationToken cancellationToken = default)
        {
            var teacherId = TeacherOf(outcome.Subject);
            var (year, month) = (outcome.Subject.Year, outcome.Subject.Month);
            var submission = await TimesheetClosing.FindSubmissionAsync(_unitOfWork, teacherId, year, month, cancellationToken);
            // Only a month still waiting for the flow goes back to the teacher; a finalized or reopened one is left as it is.
            if (submission?.Status != TimesheetSubmissionStatus.Submitted) return;

            var user = await _currentUser.GetAsync(cancellationToken);
            submission.Status = TimesheetSubmissionStatus.Reopened;
            submission.FinalizedAt = null;
            submission.ResolvedBy = user.Username;
            submission.UpdatedBy = user.Username;
            submission.UpdatedDate = DateTime.UtcNow;
            await _unitOfWork.TimesheetSubmissions.UpdateAsync(submission);
            await _log.SubmissionAsync(teacherId, outcome.Subject.DisplayName, year, month, TimesheetSubmissionStatus.Submitted, TimesheetSubmissionStatus.Reopened, cancellationToken,
                string.IsNullOrWhiteSpace(outcome.Reason) ? TimesheetMessages.ApprovalRejectedReason : outcome.Reason);
        }

        public Task HandleChangesRequestedAsync(ApprovalOutcome outcome, CancellationToken cancellationToken = default) => HandleRejectedAsync(outcome, cancellationToken);

        public ApprovalBusinessLink GetSafeBusinessLink(ApprovalSubject subject) =>
            new(TimesheetMessages.ApprovalRouteMonth, $"year={subject.Year}&month={subject.Month}");

        private static Guid TeacherOf(ApprovalSubject subject) =>
            subject.SubjectUserId ?? throw new InvalidOperationException(TimesheetMessages.ApprovalSubjectMissing);
    }
}
