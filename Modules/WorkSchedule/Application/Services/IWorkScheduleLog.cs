using Domain.Entities.WorkSchedule;
using Domain.Enums;

namespace Modules.WorkSchedule.Application.Services
{
    /// <summary>Records the changes of this module in the shared audit trail (<see cref="BuildingBlocks.Audit.IAuditTrail"/>) and words them in Vietnamese; staged in the request's unit of work.</summary>
    public interface IWorkScheduleLog
    {
        Task AddAsync(WorkScheduleAction action, Guid? orgUnitId, Guid? employeeId, string? sourceKey = null, Guid? ruleId = null, Guid? shiftId = null,
            string? before = null, string? after = null, string? reason = null, Guid? alsoNotifyEmployeeId = null, CancellationToken cancellationToken = default);

        string Describe(WorkOccurrence session, string employeeName);

        string Describe(WorkScheduleRule rule, string employeeName);

        string Describe(WorkShift shift);
    }
}
