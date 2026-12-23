using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using System.Text.Json.Serialization;
using Modules.Payroll.Authorization;

namespace Modules.Payroll.Application.Commands.RejectKpiChange
{
    /// <summary>Refuses a pending KPI change; the KPI in force stays as it was.</summary>
    public class RejectKpiChangeCommand : IRequest<bool>, IUnitScopedRequest
    {
        public Guid Id { get; set; }
        /// <summary>Why it was refused; required, the requester is told.</summary>
        public string Note { get; set; } = string.Empty;

        [JsonIgnore]
        public string ScopePermission => PayrollAuthorizationCatalog.KpiApprove;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
