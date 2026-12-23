using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using System.Text.Json.Serialization;
using Modules.Payroll.Authorization;

namespace Modules.Payroll.Application.Commands.ApproveKpiChange
{
    /// <summary>Approves a pending KPI change, which then becomes the class's KPI for the month.</summary>
    public class ApproveKpiChangeCommand : IRequest<bool>, IUnitScopedRequest
    {
        public Guid Id { get; set; }
        public string Note { get; set; } = string.Empty;

        [JsonIgnore]
        public string ScopePermission => PayrollAuthorizationCatalog.KpiApprove;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
