using FluentValidation;
using Modules.Organization.Application.Commands.SaveAssignment;
using Modules.Organization.Application.Messages;

namespace Modules.Organization.Application.Validators
{
    public sealed class SaveAssignmentCommandValidator : AbstractValidator<SaveAssignmentCommand>
    {
        public SaveAssignmentCommandValidator()
        {
            RuleFor(x => x.EmployeeId).NotEmpty().WithMessage(OrganizationMessages.AssignmentEmployeeRequired);
            RuleFor(x => x.OrgUnitId).NotEmpty().WithMessage(OrganizationMessages.AssignmentOrgUnitRequired);
            RuleFor(x => x.PositionId).NotEmpty().WithMessage(OrganizationMessages.AssignmentPositionRequired);
            RuleFor(x => x.EffectiveFrom).NotEmpty().WithMessage(OrganizationMessages.AssignmentStartRequired);
            RuleFor(x => x.EffectiveTo)
                .Must((command, to) => to == null || to.Value.Date >= command.EffectiveFrom.Date)
                .WithMessage(OrganizationMessages.AssignmentEndBeforeStart);
            RuleFor(x => x.Note).MaximumLength(500).WithMessage(OrganizationMessages.EmployeeNoteTooLong);
        }
    }
}
