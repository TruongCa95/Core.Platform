using FluentValidation;
using Modules.Approval.Application.Commands.RejectApprovalTask;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class RejectApprovalTaskCommandValidator : AbstractValidator<RejectApprovalTaskCommand>
    {
        public RejectApprovalTaskCommandValidator()
        {
            RuleFor(x => x.TaskId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
            RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(40).WithMessage(ApprovalMessages.IdempotencyKeyRequired);
            RuleFor(x => x.Reason).NotEmpty().WithMessage(ApprovalMessages.ReasonRequired).MaximumLength(500).WithMessage(ApprovalMessages.ReasonTooLong);
        }
    }
}
