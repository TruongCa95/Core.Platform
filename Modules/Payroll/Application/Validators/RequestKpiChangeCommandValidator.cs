using FluentValidation;
using Modules.Payroll.Application.Commands.RequestKpiChange;

namespace Modules.Payroll.Application.Validators
{
    public class RequestKpiChangeCommandValidator : AbstractValidator<RequestKpiChangeCommand>
    {
        public RequestKpiChangeCommandValidator()
        {
            this.MonthMustExist(x => (x.Year, x.Month));
            RuleFor(x => x.ClassroomId).NotEmpty().WithMessage("Chưa chọn lớp.");
            RuleFor(x => x.KPI).IsInEnum().WithMessage("Mức KPI không hợp lệ.");
            RuleFor(x => x.Note)
                .Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Vui lòng nhập lý do đạt KPI.")
                .MaximumLength(500).WithMessage("Lý do không được dài quá 500 ký tự.");
        }
    }
}
