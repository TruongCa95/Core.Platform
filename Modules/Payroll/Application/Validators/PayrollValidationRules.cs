using BuildingBlocks.Helpers;
using FluentValidation;

namespace Modules.Payroll.Application.Validators
{
    /// <summary>Rules on plain input shared by the Payroll validators (rules that need the database stay in the handlers).</summary>
    public static class PayrollValidationRules
    {
        /// <summary>The (year, month) picked by <paramref name="month"/> must be a real month.</summary>
        public static void MonthMustExist<T>(this AbstractValidator<T> validator, Func<T, (int Year, int Month)> month, string message = "Tháng không hợp lệ.")
        {
            validator.RuleFor(x => x).Must(x => { var (y, m) = month(x); return CalendarMonth.IsValid(y, m); }).WithMessage(message);
        }
    }
}
