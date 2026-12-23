using BuildingBlocks.Authorization.Enforcement;
using MediatR;
using System.Text.Json.Serialization;
using Modules.Payroll.Authorization;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetListTeacherClassMonthlyKPI
{
    public class GetListTeacherClassMonthlyKPIQuery : IRequest<List<TeacherClassMonthlyKPIDTO>>, IUnitScopedRequest
    {
        public Guid? ClassroomId { get; set; }
        public int? Year { get; set; }
        public int? Month { get; set; }

        [JsonIgnore]
        public string ScopePermission => PayrollAuthorizationCatalog.KpiView;

        [JsonIgnore]
        public UnitScope Scope { get; set; } = UnitScope.None;
    }
}
