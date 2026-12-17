using FluentValidation;
using Modules.Timesheet.Application.Queries.GetListMonthClosingStatus;

namespace Modules.Timesheet.Application.Validators
{
    public sealed class GetListMonthClosingStatusQueryValidator : AbstractValidator<GetListMonthClosingStatusQuery>
    {
        public GetListMonthClosingStatusQueryValidator()
        {
            RuleFor(x => x).Must(x => x.ParseMonths() != null)
                .WithMessage("Danh sách tháng không hợp lệ (dạng năm-tháng, cách nhau bởi dấu phẩy, ví dụ 2025-6,2025-7).");
            RuleFor(x => x).Must(x => (x.ParseMonths()?.Count ?? 0) <= GetListMonthClosingStatusQuery.MaxMonths)
                .WithMessage($"Chỉ hỏi được tối đa {GetListMonthClosingStatusQuery.MaxMonths} tháng một lần.");
        }
    }
}
