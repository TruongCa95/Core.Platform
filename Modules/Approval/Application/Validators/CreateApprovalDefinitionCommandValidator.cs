using FluentValidation;
using Modules.Approval.Application.Commands.CreateApprovalDefinition;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class CreateApprovalDefinitionCommandValidator : AbstractValidator<CreateApprovalDefinitionCommand>
    {
        public CreateApprovalDefinitionCommandValidator()
        {
            RuleFor(x => x.ProcessType).NotEmpty().MaximumLength(60).WithMessage(ApprovalMessages.ProcessTypeRequired);
            RuleFor(x => x.Name).NotEmpty().MaximumLength(150).WithMessage(ApprovalMessages.NameRequired);
        }
    }
}
