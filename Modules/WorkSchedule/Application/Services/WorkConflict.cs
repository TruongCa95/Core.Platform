using Modules.WorkSchedule.Contracts;

namespace Modules.WorkSchedule.Application.Services
{
    /// <summary>A work session that shares time with a teaching session of the same person.</summary>
    public sealed record WorkConflict(WorkOccurrence Work, TeachingSession Teaching, DateTime OverlapStartUtc, DateTime OverlapEndUtc);
}
