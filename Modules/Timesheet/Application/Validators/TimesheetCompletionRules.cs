using BuildingBlocks.Helpers;
using FluentValidation;

namespace Modules.Timesheet.Application.Validators
{
    /// <summary>A session can be marked as taught on its own day or later (Vietnam's day), never ahead of it.</summary>
    public static class TimesheetCompletionRules
    {
        public const string NotYetMessage = "Chưa đến ngày dạy nên chưa thể xác nhận \"Đã dạy xong\".";

        public static bool IsAllowed(bool isCompleted, DateTime date) => !isCompleted || date.Date <= VietnamTime.Today;

        public static void Apply<T>(AbstractValidator<T> validator, Func<T, bool> isCompleted, Func<T, DateTime> date)
        {
            validator.RuleFor(x => x)
                .Must(x => IsAllowed(isCompleted(x), date(x)))
                .WithName("IsCompleted")
                .WithMessage(NotYetMessage);
        }
    }
}
