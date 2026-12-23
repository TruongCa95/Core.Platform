using FluentValidation;
using Modules.WorkSchedule.Application.Commands.EndWorkRule;
using Modules.WorkSchedule.Application.Messages;

namespace Modules.WorkSchedule.Application.Validators
{
    public sealed class EndWorkRuleCommandValidator : AbstractValidator<EndWorkRuleCommand>
    {
        public EndWorkRuleCommandValidator()
        {
            RuleFor(x => x.Version).GreaterThan(0).WithMessage(WorkScheduleMessages.VersionRequired);
            RuleFor(x => x.From).NotEqual(default(DateTime)).WithMessage(WorkScheduleMessages.DateRequired);
            RuleFor(x => x.Reason).MaximumLength(500).WithMessage(WorkScheduleMessages.ReasonTooLong);
        }
    }
}
