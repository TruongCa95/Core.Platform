using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using MediatR;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Application.Commands.CreateWorkEntry
{
    /// <summary>
    /// A one-off shift (no rule). Either a named shift (<see cref="WorkShiftId"/>), whose name and hours are copied, or free
    /// hours with a name. The person must hold the position at the unit on that day.
    /// </summary>
    public sealed class CreateWorkEntryCommand : IRequest<string>, IUnitScopedRequest, IReferencesOrgUnits
    {
        public Guid EmployeeId { get; set; }

        public DateTime WorkDate { get; set; }

        public Guid OrgUnitId { get; set; }

        public Guid PositionId { get; set; }

        public Guid? WorkShiftId { get; set; }

        /// <summary>Free shift: its name, "HH:mm" hours, break and time zone (used only without <see cref="WorkShiftId"/>).</summary>
        public string? ShiftName { get; set; }

        public string? StartTime { get; set; }

        public string? EndTime { get; set; }

        public int BreakMinutes { get; set; }

        public string? TimeZoneId { get; set; }

        public string? Note { get; set; }

        /// <summary>Required when the day has already passed.</summary>
        public string? Reason { get; set; }

        [JsonIgnore]
        public string ScopePermission => WorkScheduleAuthorizationCatalog.ScheduleManage;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;

        public IEnumerable<Guid?> ReferencedOrgUnitIds() => new Guid?[] { OrgUnitId };
    }
}
