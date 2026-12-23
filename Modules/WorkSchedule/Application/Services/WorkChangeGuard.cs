using System.Data;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Helpers;
using BuildingBlocks.Models;
using Modules.WorkSchedule.Application.Messages;
using Modules.WorkSchedule.Authorization;
using Modules.WorkSchedule.Contracts;

namespace Modules.WorkSchedule.Application.Services
{
    /// <inheritdoc />
    public sealed class WorkChangeGuard : IWorkChangeGuard
    {
        private readonly IPermissionService _permissions;
        private readonly IWorkAttendanceLock _attendance;
        private readonly IWorkScheduleReader _reader;
        private readonly IWorkScheduleCalculator _calculator;

        public WorkChangeGuard(IPermissionService permissions, IWorkAttendanceLock attendance, IWorkScheduleReader reader, IWorkScheduleCalculator calculator)
        {
            _permissions = permissions;
            _attendance = attendance;
            _reader = reader;
            _calculator = calculator;
        }

        public async Task EnsureCanChangeAsync(IEnumerable<WorkOccurrence> sessions, string? reason, CancellationToken cancellationToken = default)
        {
            var list = sessions.ToList();
            var today = VietnamTime.Today;
            var past = list.Where(s => s.WorkDate < today).ToList();
            if (past.Count > 0)
            {
                var editPast = await _permissions.GetScopeAsync(WorkScheduleAuthorizationCatalog.EditPast, cancellationToken);
                var refused = past.FirstOrDefault(s => !editPast.Includes(s.OrgUnitId));
                if (refused != null) throw new OperationNotAllowedException(string.Format(WorkScheduleMessages.PastNeedsPermission, refused.WorkDate));
                if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException(WorkScheduleMessages.ReasonRequired);
            }
            foreach (var session in list)
                if (await _attendance.IsLockedAsync(session.SourceKey, cancellationToken))
                    throw new DuplicateNameException(WorkScheduleMessages.AttendanceClosed);
        }

        public async Task EnsureCanChangeRulePastAsync(Guid ruleId, DateTime fromDay, string? reason, CancellationToken cancellationToken = default)
        {
            var yesterday = VietnamTime.Today.AddDays(-1);
            for (var start = fromDay.Date; start <= yesterday; start = start.AddDays(_calculator.MaxRangeDays))
            {
                var end = start.AddDays(_calculator.MaxRangeDays - 1);
                if (end > yesterday) end = yesterday;
                var sessions = (await _reader.GetAsync(start, end, UnitScope.All, null, cancellationToken)).Where(s => s.RuleId == ruleId).ToList();
                await EnsureCanChangeAsync(sessions, reason, cancellationToken);
            }
        }
    }
}
