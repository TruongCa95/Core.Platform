using Domain.Enums;
using FluentValidation;
using Modules.Payroll.Application.Commands.UpsertTaxContractType;
using Modules.Payroll.Application.Commands.UpsertTaxRule;
using Modules.Payroll.Application.Commands.UpsertTeacherTaxProfile;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Validators
{
    public class UpsertTaxRuleCommandValidator : AbstractValidator<UpsertTaxRuleCommand>
    {
        public UpsertTaxRuleCommandValidator()
        {
            this.MonthMustExist(x => (x.EffectiveYear, x.EffectiveMonth), "Tháng áp dụng không hợp lệ.");
            // The calculator's own checks, so what is saved is exactly what it can compute.
            RuleFor(x => x).Custom((x, context) =>
            {
                var brackets = x.Method == TaxMethod.Progressive ? x.Brackets ?? new List<TaxBracket>() : new List<TaxBracket>();
                var error = TaxCalculator.Validate(x.Method, x.Rate, x.Threshold, x.PersonalDeduction, x.DependentDeduction, brackets);
                if (error != null) context.AddFailure(error);
            });
        }
    }
}
