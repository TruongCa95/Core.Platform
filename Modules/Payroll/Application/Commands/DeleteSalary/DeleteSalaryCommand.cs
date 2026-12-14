using MediatR;

namespace Modules.Payroll.Application.Commands.DeleteSalary
{
    public class DeleteSalaryCommand : IRequest<bool>
    {
        public Guid Id { get; set; }

        public DeleteSalaryCommand(Guid id)
        {
            Id = id;
        }
    }
}
