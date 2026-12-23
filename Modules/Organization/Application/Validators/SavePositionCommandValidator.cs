using FluentValidation;
using Modules.Organization.Application.Commands.SavePosition;
using Modules.Organization.Application.Messages;

namespace Modules.Organization.Application.Validators
{
    public sealed class SavePositionCommandValidator : AbstractValidator<SavePositionCommand>
    {
        public SavePositionCommandValidator()
        {
            RuleFor(x => x.Code)
                .NotEmpty().WithMessage(OrganizationMessages.PositionCodeRequired)
                .Matches("^[A-Za-z][A-Za-z0-9_]{0,29}$").WithMessage(OrganizationMessages.PositionCodeInvalid);
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage(OrganizationMessages.PositionNameRequired)
                .MaximumLength(100).WithMessage(OrganizationMessages.PositionNameTooLong);
        }
    }
}
