using FluentValidation;
using Modules.Organization.Application.Commands.ImportTeachers;
using Modules.Organization.Application.Messages;

namespace Modules.Organization.Application.Validators
{
    public sealed class ImportTeachersCommandValidator : AbstractValidator<ImportTeachersCommand>
    {
        public ImportTeachersCommandValidator()
        {
            RuleFor(x => x.PositionId).NotEmpty().WithMessage(OrganizationMessages.ImportPositionRequired);
        }
    }
}
