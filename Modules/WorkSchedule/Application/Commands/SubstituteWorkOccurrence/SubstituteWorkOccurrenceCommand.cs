using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Application.Commands.SubstituteWorkOccurrence
{
    /// <summary>
    /// Hands one session to another person. Its <c>SourceKey</c> stays, so the slot is the same; the substitute must hold the
    /// session's position at its unit that day. Giving it back to the person it was made for ends the substitution.
    /// </summary>
    public sealed class SubstituteWorkOccurrenceCommand : IRequest<Unit>, IUnitScopedRequest
    {
        public string SourceKey { get; set; } = string.Empty;

        public Guid EmployeeId { get; set; }

        /// <summary>Required when the day has already passed.</summary>
        public string? Reason { get; set; }

        [JsonIgnore]
        public string ScopePermission => WorkScheduleAuthorizationCatalog.ScheduleManage;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
