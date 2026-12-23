using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using System.Text.Json.Serialization;
using Modules.Payroll.Authorization;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetKpiMonthInfo
{
    /// <summary>Which classes' KPI of the month can no longer change (the KPI screen disables their editing).</summary>
    public class GetKpiMonthInfoQuery : IRequest<KpiMonthInfoDTO>, IUnitScopedRequest
    {
        public int Year { get; set; }
        public int Month { get; set; }

        [JsonIgnore]
        public string ScopePermission => PayrollAuthorizationCatalog.KpiView;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
