using FluentValidation;
using Modules.WorkSchedule.Application.Commands.ChangeWorkOccurrence;
using Modules.WorkSchedule.Application.Helpers;
using Modules.WorkSchedule.Application.Messages;

namespace Modules.WorkSchedule.Application.Validators
{
    public sealed class ChangeWorkOccurrenceCommandValidator : AbstractValidator<ChangeWorkOccurrenceCommand>
    {
        public ChangeWorkOccurrenceCommandValidator()
        {
            RuleFor(x => x.SourceKey).NotEmpty().WithMessage(WorkScheduleMessages.SourceKeyRequired).MaximumLength(100);
            RuleFor(x => x).Must(x => x.WorkShiftId != null || x.StartTime != null || x.EndTime != null || x.BreakMinutes != null || x.Note != null)
                .WithMessage(WorkScheduleMessages.NothingToChange);
            RuleFor(x => x.StartTime).Must(t => t == null || WorkClock.TryParse(t, out _)).WithMessage(WorkScheduleMessages.TimeFormatInvalid);
            RuleFor(x => x.EndTime).Must(t => t == null || WorkClock.TryParse(t, out _)).WithMessage(WorkScheduleMessages.TimeFormatInvalid);
            RuleFor(x => x.BreakMinutes).Must(b => b == null || b >= 0).WithMessage(WorkScheduleMessages.BreakTooLong);
            RuleFor(x => x.Note).MaximumLength(500).WithMessage(WorkScheduleMessages.NoteTooLong);
            RuleFor(x => x.Reason).MaximumLength(500).WithMessage(WorkScheduleMessages.ReasonTooLong);
        }
    }
}
