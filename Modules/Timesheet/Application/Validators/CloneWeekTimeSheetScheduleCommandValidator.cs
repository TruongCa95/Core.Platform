using FluentValidation;
using Modules.Timesheet.Application.Commands.CloneWeekTimeSheetSchedule;
using Modules.Timesheet.Application.Helpers;

namespace Modules.Timesheet.Application.Validators
{
    public class CloneWeekTimeSheetScheduleCommandValidator : AbstractValidator<CloneWeekTimeSheetScheduleCommand>
    {
        public CloneWeekTimeSheetScheduleCommandValidator()
        {
            RuleFor(x => x.SourceWeekDate)
                .NotEmpty().WithMessage("Ngày của tuần nguồn là bắt buộc.");

            RuleFor(x => x.TargetWeekDate)
                .NotEmpty().WithMessage("Ngày của tuần đích là bắt buộc.");

            RuleFor(x => x)
                .Must(x => TimeSheetScheduleHelper.GetWeekStart(x.SourceWeekDate) != TimeSheetScheduleHelper.GetWeekStart(x.TargetWeekDate))
                .When(x => x.SourceWeekDate != default && x.TargetWeekDate != default)
                .WithMessage("Tuần nguồn và tuần đích không được trùng nhau.");
        }
    }
}
