using FluentValidation;
using Modules.Payroll.Application.Commands.ApproveKpiChange;

namespace Modules.Payroll.Application.Validators
{
    public class ApproveKpiChangeCommandValidator : AbstractValidator<ApproveKpiChangeCommand>
    {
        public ApproveKpiChangeCommandValidator()
        {
            RuleFor(x => x.Id).NotEmpty().WithMessage("Thiếu yêu cầu cần duyệt.");
            RuleFor(x => x.Note).MaximumLength(500).WithMessage("Ghi chú không được dài quá 500 ký tự.");
        }
    }
}
