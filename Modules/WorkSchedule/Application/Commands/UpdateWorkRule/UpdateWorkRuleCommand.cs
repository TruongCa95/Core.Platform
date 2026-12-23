using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using BuildingBlocks.Identity;
using MediatR;
using Modules.WorkSchedule.Application.Commands.CreateWorkRule;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Application.Commands.UpdateWorkRule
{
    /// <summary>
    /// Changes a rule from <see cref="ApplyFrom"/> on: the rule ends the day before and a new one starts (D2-2), so earlier
    /// months keep their sessions and keys. <see cref="Version"/> is the one the caller read; if someone changed the
    /// rule since, the change is refused (409).
    /// </summary>
    public sealed class UpdateWorkRuleCommand : IRequest<SaveWorkRuleResult>, IUnitScopedRequest, IReferencesOrgUnits
    {
        [JsonIgnore]
        public Guid Id { get; set; }

        public int Version { get; set; }

        public DateTime ApplyFrom { get; set; }

        public Guid EmployeeId { get; set; }

        public Guid WorkShiftId { get; set; }

        public Guid OrgUnitId { get; set; }

        public Guid PositionId { get; set; }

        public int DaysOfWeek { get; set; }

        /// <summary>The new last day; null = open ended.</summary>
        public DateTime? EffectiveTo { get; set; }

        public string? Note { get; set; }

        /// <summary>Required when the change reaches days that have already passed.</summary>
        public string? Reason { get; set; }

        [JsonIgnore]
        public string ScopePermission => WorkScheduleAuthorizationCatalog.ScheduleManage;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;

        public IEnumerable<Guid?> ReferencedOrgUnitIds() => new Guid?[] { OrgUnitId };
    }
}
