using FluentValidation;
using Modules.Payroll.Application.Commands.RejectKpiChange;

namespace Modules.Payroll.Application.Validators
{
    public class RejectKpiChangeCommandValidator : AbstractValidator<RejectKpiChangeCommand>
    {
        public RejectKpiChangeCommandValidator()
        {
            RuleFor(x => x.Id).NotEmpty().WithMessage("Thiếu yêu cầu cần từ chối.");
            RuleFor(x => x.Note)
                .Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Vui lòng nhập lý do từ chối.")
                .MaximumLength(500).WithMessage("Lý do không được dài quá 500 ký tự.");
        }
    }
}
