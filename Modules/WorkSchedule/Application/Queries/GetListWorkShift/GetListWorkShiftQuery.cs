using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Application.Queries.GetListWorkShift
{
    /// <summary>
    /// The shifts the caller can use: those of the units in their scope and the shifts of no unit. <see cref="OnDate"/> keeps
    /// only those usable that day; inactive ones appear only with <see cref="IncludeInactive"/> (the management screen).
    /// </summary>
    public sealed class GetListWorkShiftQuery : IRequest<List<WorkShiftResult>>, IUnitScopedRequest
    {
        public DateTime? OnDate { get; set; }

        public bool IncludeInactive { get; set; }

        [JsonIgnore]
        public string ScopePermission => WorkScheduleAuthorizationCatalog.ShiftView;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
