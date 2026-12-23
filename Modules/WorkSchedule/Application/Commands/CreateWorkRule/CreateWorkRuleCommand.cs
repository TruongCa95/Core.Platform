using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using MediatR;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Application.Commands.CreateWorkRule
{
    /// <summary>
    /// A weekly rule: this person works this shift on these weekdays at this unit, as this position, between two dates.
    /// Its sessions are computed, never stored. The person must hold that position at that unit on the first day.
    /// </summary>
    public sealed class CreateWorkRuleCommand : IRequest<SaveWorkRuleResult>, IUnitScopedRequest, IReferencesOrgUnits
    {
        public Guid EmployeeId { get; set; }

        public Guid WorkShiftId { get; set; }

        public Guid OrgUnitId { get; set; }

        public Guid PositionId { get; set; }

        /// <summary>Bit mask of the weekdays: Monday 1, Tuesday 2, Wednesday 4, Thursday 8, Friday 16, Saturday 32, Sunday 64.</summary>
        public int DaysOfWeek { get; set; }

        public DateTime EffectiveFrom { get; set; }

        public DateTime? EffectiveTo { get; set; }

        public string? Note { get; set; }

        /// <summary>Required when the rule starts in the past (the caller also needs the permission to edit the past).</summary>
        public string? Reason { get; set; }

        [JsonIgnore]
        public string ScopePermission => WorkScheduleAuthorizationCatalog.ScheduleManage;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;

        public IEnumerable<Guid?> ReferencedOrgUnitIds() => new Guid?[] { OrgUnitId };
    }
}
