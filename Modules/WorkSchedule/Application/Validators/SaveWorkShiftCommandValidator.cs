using System.Text.RegularExpressions;
using BuildingBlocks.Helpers;
using FluentValidation;
using Modules.WorkSchedule.Application.Commands.SaveWorkShift;
using Modules.WorkSchedule.Application.Helpers;
using Modules.WorkSchedule.Application.Messages;

namespace Modules.WorkSchedule.Application.Validators
{
    public sealed class SaveWorkShiftCommandValidator : AbstractValidator<SaveWorkShiftCommand>
    {
        private static readonly Regex Code = new("^[A-Za-z][A-Za-z0-9_]{0,29}$", RegexOptions.Compiled);

        public SaveWorkShiftCommandValidator()
        {
            RuleFor(x => x.Code).NotEmpty().WithMessage(WorkScheduleMessages.ShiftCodeRequired)
                .Must(code => Code.IsMatch(code.Trim())).WithMessage(WorkScheduleMessages.ShiftCodeInvalid);
            RuleFor(x => x.Name).NotEmpty().WithMessage(WorkScheduleMessages.ShiftNameRequired)
                .MaximumLength(100).WithMessage(WorkScheduleMessages.ShiftNameTooLong);
            RuleFor(x => x.StartTime).Must(t => WorkClock.TryParse(t, out _)).WithMessage(WorkScheduleMessages.TimeFormatInvalid);
            RuleFor(x => x.EndTime).Must(t => WorkClock.TryParse(t, out _)).WithMessage(WorkScheduleMessages.TimeFormatInvalid);
            RuleFor(x => x.BreakMinutes).GreaterThanOrEqualTo(0).WithMessage(WorkScheduleMessages.BreakTooLong);
            RuleFor(x => x.TimeZoneId).NotEmpty().WithMessage(WorkScheduleMessages.ShiftTimeZoneRequired).MaximumLength(64);
            RuleFor(x => x.ValidTo)
                .Must((command, to) => to == null || command.ValidFrom == null || to.Value.Date >= command.ValidFrom.Value.Date)
                .WithMessage(WorkScheduleMessages.ShiftValidityInvalid);
            RuleFor(x => x.ApplyToRulesFrom)
                .Must(day => day == null || day.Value.Date >= VietnamTime.Today).WithMessage(WorkScheduleMessages.ApplyFromInPast);
        }
    }
}
