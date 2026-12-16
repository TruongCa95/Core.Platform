using MediatR;

namespace Modules.Payroll.Application.Commands.DeleteTaxRule
{
    /// <summary>Removes a version: the months it covered fall back to the version before it.</summary>
    public class DeleteTaxRuleCommand : IRequest<bool>
    {
        public Guid Id { get; set; }

        public DeleteTaxRuleCommand(Guid id)
        {
            Id = id;
        }
    }
}
