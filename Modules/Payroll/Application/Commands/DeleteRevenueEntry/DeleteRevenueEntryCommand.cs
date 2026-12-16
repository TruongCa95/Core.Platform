using MediatR;

namespace Modules.Payroll.Application.Commands.DeleteRevenueEntry
{
    public class DeleteRevenueEntryCommand : IRequest<bool>
    {
        public Guid Id { get; set; }

        public DeleteRevenueEntryCommand(Guid id)
        {
            Id = id;
        }
    }
}
