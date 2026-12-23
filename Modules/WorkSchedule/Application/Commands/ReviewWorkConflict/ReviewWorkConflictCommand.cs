using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.WorkSchedule.Authorization;

namespace Modules.WorkSchedule.Application.Commands.ReviewWorkConflict
{
    /// <summary>
    /// "Seen and accepted": hides the warning that a work session overlaps a teaching session (D2-5). Repeating it is safe.
    /// It changes neither schedule nor any pay.
    /// </summary>
    public sealed class ReviewWorkConflictCommand : IRequest<Unit>, IUnitScopedRequest
    {
        public string WorkSourceKey { get; set; } = string.Empty;

        public Guid TeachingScheduleId { get; set; }

        public string? Note { get; set; }

        [JsonIgnore]
        public string ScopePermission => WorkScheduleAuthorizationCatalog.ConflictReview;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
