using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Application.Queries.GetWorkSchedule
{
    /// <summary>
    /// The computed schedule of a period (at most 93 days) for the units in the caller's scope; <see cref="EmployeeId"/> and
    /// <see cref="OrgUnitId"/> (its sub-units included) only narrow it. Days are Vietnam-style local dates of each shift.
    /// </summary>
    public sealed class GetWorkScheduleQuery : IRequest<IReadOnlyList<WorkOccurrenceResult>>, IUnitScopedRequest
    {
        public DateTime From { get; set; }

        public DateTime To { get; set; }

        public Guid? EmployeeId { get; set; }

        public Guid? OrgUnitId { get; set; }

        [JsonIgnore]
        public string ScopePermission => WorkScheduleAuthorizationCatalog.ScheduleView;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
