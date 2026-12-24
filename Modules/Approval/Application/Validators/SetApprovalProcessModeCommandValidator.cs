using FluentValidation;
using Modules.Approval.Application.Commands.SetApprovalProcessMode;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class SetApprovalProcessModeCommandValidator : AbstractValidator<SetApprovalProcessModeCommand>
    {
        public SetApprovalProcessModeCommandValidator()
        {
            RuleFor(x => x.ProcessType).NotEmpty().MaximumLength(60).WithMessage(ApprovalMessages.ProcessTypeRequired);
            RuleFor(x => x.Mode).IsInEnum().WithMessage(ApprovalMessages.ModeInvalid);
            RuleFor(x => x.EnabledFromMonth).InclusiveBetween(1, 12).When(x => x.EnabledFromMonth != null).WithMessage(ApprovalMessages.MonthInvalid);
            RuleFor(x => x.EnabledToMonth).InclusiveBetween(1, 12).When(x => x.EnabledToMonth != null).WithMessage(ApprovalMessages.MonthInvalid);
            RuleFor(x => x.EnabledFromYear).InclusiveBetween(2000, 2200).When(x => x.EnabledFromYear != null).WithMessage(ApprovalMessages.MonthInvalid);
            RuleFor(x => x.EnabledToYear).InclusiveBetween(2000, 2200).When(x => x.EnabledToYear != null).WithMessage(ApprovalMessages.MonthInvalid);
        }
    }
}
