using MediatR;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.GetListTeacherClassMonthlyKPI
{
    public class GetListTeacherClassMonthlyKPIQuery : IRequest<List<TeacherClassMonthlyKPIDTO>>
    {
        public Guid? ClassroomId { get; set; }
        public int? Year { get; set; }
        public int? Month { get; set; }
    }
}
