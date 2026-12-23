namespace Modules.WorkSchedule.Application.Services
{
    /// <summary>A shift placed on a day: exact UTC moments and the paid minutes (length minus the break).</summary>
    public sealed record WorkTimes(DateTime StartUtc, DateTime EndUtc, int PlannedMinutes);
}
