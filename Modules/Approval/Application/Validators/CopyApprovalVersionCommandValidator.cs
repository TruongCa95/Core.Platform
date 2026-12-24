using FluentValidation;
using Modules.Approval.Application.Commands.CopyApprovalVersion;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class CopyApprovalVersionCommandValidator : AbstractValidator<CopyApprovalVersionCommand>
    {
        public CopyApprovalVersionCommandValidator()
        {
            RuleFor(x => x.DefinitionId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
            RuleFor(x => x.FromVersionId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
        }
    }
}
