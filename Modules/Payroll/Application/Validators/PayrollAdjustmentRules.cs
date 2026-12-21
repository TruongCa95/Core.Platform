using System.Linq.Expressions;
using FluentValidation;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Validators
{
    /// <summary>Plain-input rules for adjustments sent with an approval or a payment.</summary>
    public static class PayrollAdjustmentRules
    {
        public const decimal MaxAmount = 1_000_000_000m;

        public static void ApplyAdjustmentRules<T>(this AbstractValidator<T> validator, Expression<Func<T, IEnumerable<PayrollAdjustmentInput>>> adjustments, Func<T, List<Guid>> teachers)
        {
            var adjustmentsOf = adjustments.Compile();
            validator.RuleForEach(adjustments).ChildRules(a =>
            {
                a.RuleFor(x => x.Kind).IsInEnum().WithMessage("Loại điều chỉnh không hợp lệ.");
                a.RuleFor(x => x.Target).IsInEnum().WithMessage("Hãy chọn tính vào Gross hay Net.");
                a.RuleFor(x => x.Amount)
                    .GreaterThan(0).WithMessage("Số tiền điều chỉnh phải lớn hơn 0.")
                    .LessThanOrEqualTo(MaxAmount).WithMessage("Số tiền điều chỉnh quá lớn.");
                a.RuleFor(x => x.Reason)
                    .Must(r => !string.IsNullOrWhiteSpace(r)).WithMessage("Vui lòng nhập lý do của khoản điều chỉnh.")
                    .MaximumLength(500).WithMessage("Lý do không được dài quá 500 ký tự.");
            });
            validator.RuleFor(x => x)
                .Must(x => adjustmentsOf(x).All(a => teachers(x).Contains(a.TeacherId)))
                .WithName("Adjustments")
                .WithMessage("Khoản điều chỉnh phải thuộc một giáo viên đang được chọn.");
        }
    }
}
