using Domain.Enums;
using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using System.Text.Json.Serialization;
using Modules.Payroll.Authorization;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetListKpiChangeRequest
{
    /// <summary>KPI change requests of a month (newest first), optionally only those in one status.</summary>
    public class GetListKpiChangeRequestQuery : IRequest<List<KpiChangeRequestDTO>>, IUnitScopedRequest
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public KpiChangeRequestStatus? Status { get; set; }

        [JsonIgnore]
        public string ScopePermission => PayrollAuthorizationCatalog.KpiView;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
