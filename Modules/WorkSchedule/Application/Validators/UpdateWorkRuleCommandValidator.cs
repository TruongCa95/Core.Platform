using FluentValidation;
using Modules.WorkSchedule.Application.Commands.UpdateWorkRule;
using Modules.WorkSchedule.Application.Messages;

namespace Modules.WorkSchedule.Application.Validators
{
    public sealed class UpdateWorkRuleCommandValidator : AbstractValidator<UpdateWorkRuleCommand>
    {
        public UpdateWorkRuleCommandValidator()
        {
            RuleFor(x => x.Version).GreaterThan(0).WithMessage(WorkScheduleMessages.VersionRequired);
            RuleFor(x => x.ApplyFrom).NotEqual(default(DateTime)).WithMessage(WorkScheduleMessages.DateRequired);
            RuleFor(x => x.EmployeeId).NotEmpty().WithMessage(WorkScheduleMessages.EmployeeRequired);
            RuleFor(x => x.WorkShiftId).NotEmpty().WithMessage(WorkScheduleMessages.ShiftRequired);
            RuleFor(x => x.OrgUnitId).NotEmpty().WithMessage(WorkScheduleMessages.UnitRequired);
            RuleFor(x => x.PositionId).NotEmpty().WithMessage(WorkScheduleMessages.PositionRequired);
            RuleFor(x => x.DaysOfWeek).InclusiveBetween(1, 127).WithMessage(WorkScheduleMessages.DaysRequired);
            RuleFor(x => x.EffectiveTo)
                .Must((command, to) => to == null || to.Value.Date >= command.ApplyFrom.Date).WithMessage(WorkScheduleMessages.EffectiveEndBeforeStart);
            RuleFor(x => x.Note).MaximumLength(500).WithMessage(WorkScheduleMessages.NoteTooLong);
            RuleFor(x => x.Reason).MaximumLength(500).WithMessage(WorkScheduleMessages.ReasonTooLong);
        }
    }
}
