using FluentValidation;
using Modules.Approval.Application.Commands.RetryApprovalApply;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class RetryApprovalApplyCommandValidator : AbstractValidator<RetryApprovalApplyCommand>
    {
        public RetryApprovalApplyCommandValidator()
        {
            RuleFor(x => x.InstanceId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
        }
    }
}
