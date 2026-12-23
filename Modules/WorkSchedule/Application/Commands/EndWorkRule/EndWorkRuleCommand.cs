using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Application.Commands.EndWorkRule
{
    /// <summary>Ends a rule: it makes no session from <see cref="From"/> on (earlier days are untouched).</summary>
    public sealed class EndWorkRuleCommand : IRequest<int>, IUnitScopedRequest
    {
        [JsonIgnore]
        public Guid Id { get; set; }

        public int Version { get; set; }

        /// <summary>The first day the rule no longer applies.</summary>
        public DateTime From { get; set; }

        /// <summary>Required when days that have already passed are affected.</summary>
        public string? Reason { get; set; }

        [JsonIgnore]
        public string ScopePermission => WorkScheduleAuthorizationCatalog.ScheduleManage;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
