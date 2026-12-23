using FluentValidation;
using Modules.Student.Application.Commands.CreateStudents;
using Modules.Student.Application.Messages;

namespace Modules.Student.Application.Validators
{
    public class CreateStudentCommandValidator : AbstractValidator<CreateStudentCommand>
    {
        public CreateStudentCommandValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage(StudentMessages.NameRequired)
                .MaximumLength(100).WithMessage(StudentMessages.NameTooLong);

            RuleFor(x => x.Grade)
                .MaximumLength(50).WithMessage(StudentMessages.GradeTooLong);

            RuleFor(x => x.Review)
                .MaximumLength(500).WithMessage(StudentMessages.ReviewTooLong);

            RuleFor(x => x.ClassroomIds)
                .NotNull().WithMessage(StudentMessages.ClassroomsRequired);

            // A new student is managed by one unit (HR extension, D1-4).
            RuleFor(x => x.OrgUnitId)
                .NotEmpty().WithMessage(StudentMessages.OrgUnitRequired);
        }
    }
}
