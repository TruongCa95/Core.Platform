using Domain.Entities.WorkSchedule;
using Domain.Repositories;

namespace Modules.WorkSchedule.Application.Services
{
    /// <inheritdoc />
    public sealed class WorkRuleEditor : IWorkRuleEditor
    {
        private readonly IUnitOfWork _unitOfWork;

        public WorkRuleEditor(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public WorkScheduleRule Copy(WorkScheduleRule source) => new()
        {
            EmployeeId = source.EmployeeId, WorkShiftId = source.WorkShiftId, ShiftName = source.ShiftName, StartTime = source.StartTime,
            EndTime = source.EndTime, BreakMinutes = source.BreakMinutes, TimeZoneId = source.TimeZoneId, OrgUnitId = source.OrgUnitId,
            PositionId = source.PositionId, DaysOfWeek = source.DaysOfWeek, EffectiveFrom = source.EffectiveFrom, EffectiveTo = source.EffectiveTo,
            Note = source.Note, Version = 1
        };

        public async Task<WorkScheduleRule> ReplaceFromAsync(WorkScheduleRule current, DateTime applyFrom, Action<WorkScheduleRule> change,
            CancellationToken cancellationToken = default)
        {
            var day = applyFrom.Date;
            if (day <= current.EffectiveFrom.Date)
            {
                change(current);
                current.Version++;
                current.UpdatedDate = DateTime.UtcNow;
                return current;
            }

            var next = Copy(current);
            next.EffectiveFrom = day;
            change(next);
            current.EffectiveTo = day.AddDays(-1);
            current.Version++;
            current.UpdatedDate = DateTime.UtcNow;
            await _unitOfWork.WorkScheduleRules.AddAsync(next);
            return next;
        }
    }
}
