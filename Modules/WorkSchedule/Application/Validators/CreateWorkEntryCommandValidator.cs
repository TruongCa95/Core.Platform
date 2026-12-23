using FluentValidation;
using Modules.WorkSchedule.Application.Commands.CreateWorkEntry;
using Modules.WorkSchedule.Application.Helpers;
using Modules.WorkSchedule.Application.Messages;

namespace Modules.WorkSchedule.Application.Validators
{
    public sealed class CreateWorkEntryCommandValidator : AbstractValidator<CreateWorkEntryCommand>
    {
        public CreateWorkEntryCommandValidator()
        {
            RuleFor(x => x.EmployeeId).NotEmpty().WithMessage(WorkScheduleMessages.EmployeeRequired);
            RuleFor(x => x.WorkDate).NotEqual(default(DateTime)).WithMessage(WorkScheduleMessages.DateRequired);
            RuleFor(x => x.OrgUnitId).NotEmpty().WithMessage(WorkScheduleMessages.UnitRequired);
            RuleFor(x => x.PositionId).NotEmpty().WithMessage(WorkScheduleMessages.PositionRequired);
            // Without a named shift the hours are typed in.
            When(x => x.WorkShiftId == null, () =>
            {
                RuleFor(x => x.ShiftName).NotEmpty().WithMessage(WorkScheduleMessages.CustomHoursRequired)
                    .MaximumLength(100).WithMessage(WorkScheduleMessages.ShiftNameTooLong);
                RuleFor(x => x.StartTime).Must(t => WorkClock.TryParse(t, out _)).WithMessage(WorkScheduleMessages.TimeFormatInvalid);
                RuleFor(x => x.EndTime).Must(t => WorkClock.TryParse(t, out _)).WithMessage(WorkScheduleMessages.TimeFormatInvalid);
                RuleFor(x => x.TimeZoneId).NotEmpty().WithMessage(WorkScheduleMessages.ShiftTimeZoneRequired).MaximumLength(64);
                RuleFor(x => x.BreakMinutes).GreaterThanOrEqualTo(0).WithMessage(WorkScheduleMessages.BreakTooLong);
            });
            RuleFor(x => x.Note).MaximumLength(500).WithMessage(WorkScheduleMessages.NoteTooLong);
            RuleFor(x => x.Reason).MaximumLength(500).WithMessage(WorkScheduleMessages.ReasonTooLong);
        }
    }
}
