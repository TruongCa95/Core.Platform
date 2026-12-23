using FluentValidation;
using Modules.Classroom.Application.Commands.CreateClassroom;
using Modules.Classroom.Application.Messages;

namespace Modules.Classroom.Application.Validators
{
    public class CreateClassroomCommandValidator : AbstractValidator<CreateClassroomCommand>
    {
        public CreateClassroomCommandValidator()
        {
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

            // A new class always belongs to a unit (HR extension, Phase 1).
            RuleFor(x => x.OrgUnitId)
                .NotEmpty().WithMessage(ClassroomMessages.OrgUnitRequired);

            RuleFor(x => x.DeliveryMode)
                .IsInEnum().WithMessage(ClassroomMessages.DeliveryModeInvalid);
        }
    }
}
