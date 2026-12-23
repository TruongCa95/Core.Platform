using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using MediatR;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Application.Commands.SaveWorkShift
{
    /// <summary>
    /// Creates a shift (no <see cref="Id"/>) or changes one. A shift of no unit (usable everywhere) needs the permission
    /// tenant-wide; a shift of a unit needs it in that unit. Changing a shift never rewrites the rules already made from it,
    /// unless <see cref="ApplyToRulesFrom"/> asks for the rules in use to take the new hours from that day on (D2-12).
    /// </summary>
    public sealed class SaveWorkShiftCommand : IRequest<Guid>, IUnitScopedRequest, IReferencesOrgUnits
    {
        public Guid? Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        /// <summary>"HH:mm", local time of <see cref="TimeZoneId"/>.</summary>
        public string StartTime { get; set; } = string.Empty;

        /// <summary>"HH:mm"; at or before the start means the shift ends the next day.</summary>
        public string EndTime { get; set; } = string.Empty;

        public int BreakMinutes { get; set; }

        public string TimeZoneId { get; set; } = string.Empty;

        /// <summary>The unit that owns the shift; null = usable in every unit.</summary>
        public Guid? OrgUnitId { get; set; }

        public DateTime? ValidFrom { get; set; }

        public DateTime? ValidTo { get; set; }

        public bool IsActive { get; set; } = true;

        /// <summary>When changing a shift: the day from which the active rules made from it take the new hours (today or later).</summary>
        public DateTime? ApplyToRulesFrom { get; set; }

        [JsonIgnore]
        public string ScopePermission => WorkScheduleAuthorizationCatalog.ShiftManage;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;

        public IEnumerable<Guid?> ReferencedOrgUnitIds() => new[] { OrgUnitId };
    }
}
