using FluentValidation;
using Modules.WorkSchedule.Application.Commands.ReviewWorkConflict;
using Modules.WorkSchedule.Application.Messages;

namespace Modules.WorkSchedule.Application.Validators
{
    public sealed class ReviewWorkConflictCommandValidator : AbstractValidator<ReviewWorkConflictCommand>
    {
        public ReviewWorkConflictCommandValidator()
        {
            RuleFor(x => x.WorkSourceKey).NotEmpty().WithMessage(WorkScheduleMessages.SourceKeyRequired).MaximumLength(100);
            RuleFor(x => x.TeachingScheduleId).NotEmpty().WithMessage(WorkScheduleMessages.ConflictNotFound);
            RuleFor(x => x.Note).MaximumLength(500).WithMessage(WorkScheduleMessages.NoteTooLong);
        }
    }
}
