using FluentValidation;
using Modules.Organization.Application.Commands.SaveEmployee;
using Modules.Organization.Application.Messages;

namespace Modules.Organization.Application.Validators
{
    public sealed class SaveEmployeeCommandValidator : AbstractValidator<SaveEmployeeCommand>
    {
        public SaveEmployeeCommandValidator()
        {
            RuleFor(x => x.Code)
                .NotEmpty().WithMessage(OrganizationMessages.EmployeeCodeRequired)
                .MaximumLength(30).WithMessage(OrganizationMessages.EmployeeCodeTooLong);
            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage(OrganizationMessages.EmployeeNameRequired)
                .MaximumLength(150).WithMessage(OrganizationMessages.EmployeeNameTooLong);
            RuleFor(x => x.Note).MaximumLength(500).WithMessage(OrganizationMessages.EmployeeNoteTooLong);
            RuleFor(x => x.Status).IsInEnum().WithMessage(OrganizationMessages.EmployeeStatusInvalid);
        }
    }
}
