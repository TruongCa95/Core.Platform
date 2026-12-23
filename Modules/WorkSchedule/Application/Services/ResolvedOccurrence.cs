using Domain.Entities.WorkSchedule;

namespace Modules.WorkSchedule.Application.Services
{
    /// <summary>A session found by its key, with the stored rows behind it (tracked, ready to change).</summary>
    /// <param name="Rule">The rule it comes from; null for a one-off shift.</param>
    /// <param name="Entry">Its stored exception or one-off row; null while it still follows its rule.</param>
    public sealed record ResolvedOccurrence(WorkOccurrence Session, WorkScheduleRule? Rule, WorkScheduleEntry? Entry);
}
