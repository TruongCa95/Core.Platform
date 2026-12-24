using FluentValidation;
using Modules.Approval.Application.Commands.RejectBackApprovalInstance;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class RejectBackApprovalInstanceCommandValidator : AbstractValidator<RejectBackApprovalInstanceCommand>
    {
        public RejectBackApprovalInstanceCommandValidator()
        {
            RuleFor(x => x.InstanceId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
            RuleFor(x => x.Reason).NotEmpty().WithMessage(ApprovalMessages.ReasonRequired).MaximumLength(500).WithMessage(ApprovalMessages.ReasonTooLong);
        }
    }
}
