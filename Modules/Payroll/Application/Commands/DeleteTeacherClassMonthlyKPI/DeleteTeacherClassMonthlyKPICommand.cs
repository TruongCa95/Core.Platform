using MediatR;

namespace Modules.Payroll.Application.Commands.DeleteTeacherClassMonthlyKPI
{
    public class DeleteTeacherClassMonthlyKPICommand : IRequest<bool>
    {
        public Guid Id { get; set; }
    }
}
