using Domain.Enums;
using FluentValidation;
using Modules.Payroll.Application.Commands.UpsertTaxContractType;
using Modules.Payroll.Application.Commands.UpsertTaxRule;
using Modules.Payroll.Application.Commands.UpsertTeacherTaxProfile;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Validators
{
    public class UpsertTaxContractTypeCommandValidator : AbstractValidator<UpsertTaxContractTypeCommand>
    {
        public UpsertTaxContractTypeCommandValidator()
        {
            RuleFor(x => x)
                .Must(x => !string.IsNullOrWhiteSpace(x.Code) && !string.IsNullOrWhiteSpace(x.Name))
                .WithMessage("Cần nhập mã và tên loại hợp đồng.");
            RuleFor(x => (x.Code ?? string.Empty).Trim().ToUpperInvariant())
                .Matches("^[A-Z0-9_]{1,40}$")
                .When(x => !string.IsNullOrWhiteSpace(x.Code))
                .WithMessage("Mã loại hợp đồng chỉ gồm chữ in hoa, số và dấu gạch dưới (tối đa 40 ký tự).");
        }
    }
}
