using MediatR;

namespace Modules.Payroll.Application.Commands.DeleteTaxContractType
{
    public class DeleteTaxContractTypeCommand : IRequest<bool>
    {
        public Guid Id { get; set; }

        public DeleteTaxContractTypeCommand(Guid id)
        {
            Id = id;
        }
    }
}
