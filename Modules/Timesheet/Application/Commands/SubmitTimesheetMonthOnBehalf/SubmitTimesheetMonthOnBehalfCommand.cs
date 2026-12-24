using System.Text.Json.Serialization;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using Modules.Timesheet.Application.Validators;
using Modules.Timesheet.Authorization;

namespace Modules.Timesheet.Application.Commands.SubmitTimesheetMonthOnBehalf
{
    /// <summary>
    /// Submits a teacher's month into the approval flow on their behalf (only once the closing date has passed, only while the
    /// flow is enforced and its policy allows it). Unit-scoped: the caller needs the permission in every unit the month touches.
    /// </summary>
    public sealed class SubmitTimesheetMonthOnBehalfCommand : IRequest<bool>, ITimesheetMonthRequest, IUnitScopedRequest
    {
        public Guid TeacherId { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }

        /// <summary>One of the codes the published policy allows (e.g. UNAVAILABLE, OTHER).</summary>
        public string ReasonCode { get; set; } = string.Empty;

        public string? Note { get; set; }

        [JsonIgnore]
        public string ScopePermission => TimesheetAuthorizationCatalog.SubmitOnBehalf;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
