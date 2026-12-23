namespace Modules.WorkSchedule.Application.Queries.GetWorkTimeZones
{
    /// <param name="IsDefault">The business default (Vietnam time): the form pre-selects it.</param>
    public sealed record WorkTimeZoneResult(string Id, string DisplayName, bool IsDefault);
}
