using FluentValidation;
using Modules.Approval.Application.Commands.SetApprovalInstanceUnits;
using Modules.Approval.Application.Messages;

namespace Modules.Approval.Application.Validators
{
    public sealed class SetApprovalInstanceUnitsCommandValidator : AbstractValidator<SetApprovalInstanceUnitsCommand>
    {
        public SetApprovalInstanceUnitsCommandValidator()
        {
            RuleFor(x => x.InstanceId).NotEmpty().WithMessage(ApprovalMessages.IdRequired);
            RuleFor(x => x.OrgUnitIds).Must(u => u.Count is >= 1 and <= 20).WithMessage(string.Format(ApprovalMessages.UnitsCount, 20));
            RuleFor(x => x.Reason).NotEmpty().WithMessage(ApprovalMessages.ReasonRequired).MaximumLength(500).WithMessage(ApprovalMessages.ReasonTooLong);
        }
    }
}
