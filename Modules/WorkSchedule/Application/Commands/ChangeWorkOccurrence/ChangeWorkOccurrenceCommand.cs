using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Application.Commands.ChangeWorkOccurrence
{
    /// <summary>
    /// Changes the hours of one session: another named shift, or free "HH:mm" hours (the zone stays). A cancelled session
    /// is brought back by changing it. Only the one day changes; the rule and the other days stay as they are.
    /// </summary>
    public sealed class ChangeWorkOccurrenceCommand : IRequest<Unit>, IUnitScopedRequest
    {
        public string SourceKey { get; set; } = string.Empty;

        public Guid? WorkShiftId { get; set; }

        public string? StartTime { get; set; }

        public string? EndTime { get; set; }

        public int? BreakMinutes { get; set; }

        public string? Note { get; set; }

        /// <summary>Required when the day has already passed.</summary>
        public string? Reason { get; set; }

        [JsonIgnore]
        public string ScopePermission => WorkScheduleAuthorizationCatalog.ScheduleManage;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
