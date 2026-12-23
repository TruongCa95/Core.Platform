using Modules.WorkSchedule.Contracts;

namespace Modules.WorkSchedule.Application.Services
{
    /// <summary>Phase 2 answer of <see cref="IWorkAttendanceLock"/>: nothing is closed yet, because no attendance exists.</summary>
    public sealed class NeverLockedWorkAttendance : IWorkAttendanceLock
    {
        public Task<bool> IsLockedAsync(string sourceKey, CancellationToken cancellationToken = default) => Task.FromResult(false);
    }
}
