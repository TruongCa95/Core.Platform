using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Application.Commands.CancelWorkOccurrence
{
    /// <summary>Cancels one session (the reason is required). Cancelling a cancelled session changes nothing and logs nothing.</summary>
    public sealed class CancelWorkOccurrenceCommand : IRequest<Unit>, IUnitScopedRequest
    {
        public string SourceKey { get; set; } = string.Empty;

        public string Reason { get; set; } = string.Empty;

        [JsonIgnore]
        public string ScopePermission => WorkScheduleAuthorizationCatalog.ScheduleManage;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
