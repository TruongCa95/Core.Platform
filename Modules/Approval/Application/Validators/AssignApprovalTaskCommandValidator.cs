using FluentValidation;
using Modules.Approval.Application.Commands.AssignApprovalTask;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class AssignApprovalTaskCommandValidator : AbstractValidator<AssignApprovalTaskCommand>
    {
        public AssignApprovalTaskCommandValidator()
        {
            RuleFor(x => x.TaskId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
            RuleFor(x => x.UserId).NotEmpty().WithMessage(ApprovalMessages.UserRequired);
            RuleFor(x => x.Reason).NotEmpty().WithMessage(ApprovalMessages.ReasonRequired).MaximumLength(500).WithMessage(ApprovalMessages.ReasonTooLong);
        }
    }
}
