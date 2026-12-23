using FluentValidation;
using Modules.Classroom.Application.Commands.UpdateClassrooms;
using Modules.Classroom.Application.Messages;

namespace Modules.Classroom.Application.Validators
{
    public class UpdateClassroomCommandValidator : AbstractValidator<UpdateClassroomCommand>
    {
        public UpdateClassroomCommandValidator()
        {
            RuleFor(x => x.Id)
                .NotEmpty().WithMessage(ClassroomMessages.IdRequired);

            RuleFor(x => x.ClassCode)
                .NotEmpty().WithMessage(ClassroomMessages.CodeRequired)
                .MaximumLength(50).WithMessage(ClassroomMessages.CodeTooLong);

            RuleFor(x => x.ClassName)
                .NotEmpty().WithMessage(ClassroomMessages.NameRequired)
                .MaximumLength(100).WithMessage(ClassroomMessages.NameTooLong);

            RuleFor(x => x.Location)
                .NotEmpty().WithMessage(ClassroomMessages.LocationRequired)
                .MaximumLength(100).WithMessage(ClassroomMessages.LocationTooLong);

            RuleFor(x => x.NumberOfStudent)
                .GreaterThan(0).WithMessage(ClassroomMessages.StudentsPositive);

            RuleFor(x => x.Level)
                .IsInEnum().WithMessage(ClassroomMessages.LevelInvalid);

            RuleFor(x => x.Status)
                .IsInEnum().WithMessage(ClassroomMessages.StatusInvalid);

            RuleFor(x => x.DeliveryMode)
                .IsInEnum().When(x => x.DeliveryMode.HasValue).WithMessage(ClassroomMessages.DeliveryModeInvalid);
        }
    }
}
