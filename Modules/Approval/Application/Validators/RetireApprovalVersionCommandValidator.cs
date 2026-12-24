using FluentValidation;
using Modules.Approval.Application.Commands.RetireApprovalVersion;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class RetireApprovalVersionCommandValidator : AbstractValidator<RetireApprovalVersionCommand>
    {
        public RetireApprovalVersionCommandValidator()
        {
            RuleFor(x => x.DefinitionId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
            RuleFor(x => x.VersionId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
        }
    }
}
