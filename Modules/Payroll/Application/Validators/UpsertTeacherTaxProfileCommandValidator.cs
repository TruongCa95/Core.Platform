using Domain.Enums;
using FluentValidation;
using Modules.Payroll.Application.Commands.UpsertTaxContractType;
using Modules.Payroll.Application.Commands.UpsertTaxRule;
using Modules.Payroll.Application.Commands.UpsertTeacherTaxProfile;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Validators
{
    public class UpsertTeacherTaxProfileCommandValidator : AbstractValidator<UpsertTeacherTaxProfileCommand>
    {
        public UpsertTeacherTaxProfileCommandValidator()
        {
            RuleFor(x => x.Dependents).InclusiveBetween(0, 50).WithMessage("Số người phụ thuộc phải từ 0 đến 50.");
            this.MonthMustExist(x => (x.EffectiveYear, x.EffectiveMonth), "Tháng áp dụng không hợp lệ.");
            // Editing a version keeps its teacher; a new one must name the teacher.
            RuleFor(x => x.TeacherId)
                .NotEqual(Guid.Empty)
                .When(x => x.Id is null || x.Id == Guid.Empty)
                .WithMessage("Cần chọn giáo viên.");
        }
    }
}
