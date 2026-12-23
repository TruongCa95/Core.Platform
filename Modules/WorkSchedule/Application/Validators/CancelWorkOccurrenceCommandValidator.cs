using FluentValidation;
using Modules.WorkSchedule.Application.Commands.CancelWorkOccurrence;
using Modules.WorkSchedule.Application.Messages;

namespace Modules.WorkSchedule.Application.Validators
{
    public sealed class CancelWorkOccurrenceCommandValidator : AbstractValidator<CancelWorkOccurrenceCommand>
    {
        public CancelWorkOccurrenceCommandValidator()
        {
            RuleFor(x => x.SourceKey).NotEmpty().WithMessage(WorkScheduleMessages.SourceKeyRequired).MaximumLength(100);
            RuleFor(x => x.Reason).NotEmpty().WithMessage(WorkScheduleMessages.ReasonRequired).MaximumLength(500).WithMessage(WorkScheduleMessages.ReasonTooLong);
        }
    }
}
