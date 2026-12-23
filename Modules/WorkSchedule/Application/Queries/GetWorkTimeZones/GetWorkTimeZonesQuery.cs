using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Application.Queries.GetWorkTimeZones
{
    /// <summary>The time zones this server knows, for the shift form (the shift stores the zone's id).</summary>
    public sealed class GetWorkTimeZonesQuery : IRequest<List<WorkTimeZoneResult>>, IUnitScopedRequest
    {
        [JsonIgnore]
        public string ScopePermission => WorkScheduleAuthorizationCatalog.ShiftView;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
