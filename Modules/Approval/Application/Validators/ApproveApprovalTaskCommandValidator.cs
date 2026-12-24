using FluentValidation;
using Modules.Approval.Application.Commands.ApproveApprovalTask;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class ApproveApprovalTaskCommandValidator : AbstractValidator<ApproveApprovalTaskCommand>
    {
        public ApproveApprovalTaskCommandValidator()
        {
            RuleFor(x => x.TaskId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
            RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(40).WithMessage(ApprovalMessages.IdempotencyKeyRequired);
        }
    }
}
