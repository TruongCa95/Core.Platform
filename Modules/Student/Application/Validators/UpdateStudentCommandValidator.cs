using FluentValidation;
using Modules.Student.Application.Commands.UpdateStudents;

namespace Modules.Student.Application.Validators
{
    public class UpdateStudentCommandValidator : AbstractValidator<UpdateStudentCommand>
    {
        public UpdateStudentCommandValidator()
        {
            RuleFor(x => x.Id)
                .NotEmpty().WithMessage("Student id is required.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Student name is required.")
                .MaximumLength(100).WithMessage("Student name cannot exceed 100 characters.");

            RuleFor(x => x.Grade)
                .MaximumLength(50).WithMessage("Grade cannot exceed 50 characters.");

            RuleFor(x => x.Review)
                .MaximumLength(500).WithMessage("Review cannot exceed 500 characters.");
        }
    }
}
