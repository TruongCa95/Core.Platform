using FluentValidation;
using Modules.WorkSchedule.Application.Commands.SubstituteWorkOccurrence;
using Modules.WorkSchedule.Application.Messages;

namespace Modules.WorkSchedule.Application.Validators
{
    public sealed class SubstituteWorkOccurrenceCommandValidator : AbstractValidator<SubstituteWorkOccurrenceCommand>
    {
        public SubstituteWorkOccurrenceCommandValidator()
        {
            RuleFor(x => x.SourceKey).NotEmpty().WithMessage(WorkScheduleMessages.SourceKeyRequired).MaximumLength(100);
            RuleFor(x => x.EmployeeId).NotEmpty().WithMessage(WorkScheduleMessages.EmployeeRequired);
            RuleFor(x => x.Reason).MaximumLength(500).WithMessage(WorkScheduleMessages.ReasonTooLong);
        }
    }
}
