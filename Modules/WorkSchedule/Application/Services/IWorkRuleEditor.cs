using Domain.Entities.WorkSchedule;

namespace Modules.WorkSchedule.Application.Services
{
    /// <summary>
    /// Changing a rule "from a day on" (D2-2): the old rule ends the day before and a new one starts, so the months
    /// already lived keep their sessions and keys. Only stages rows; the checks belong to the command.
    /// </summary>
    public interface IWorkRuleEditor
    {
        /// <summary>A copy that starts as <paramref name="source"/> but is a new rule (new id, version 1).</summary>
        WorkScheduleRule Copy(WorkScheduleRule source);

        /// <summary>
        /// Applies <paramref name="change"/> to the rule from <paramref name="applyFrom"/> on and returns the rule that now holds
        /// those days: the same rule when the change reaches its first day, else a new one (the old one is ended).
        /// </summary>
        Task<WorkScheduleRule> ReplaceFromAsync(WorkScheduleRule current, DateTime applyFrom, Action<WorkScheduleRule> change, CancellationToken cancellationToken = default);
    }
}
