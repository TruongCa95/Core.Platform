using FluentValidation;
using Modules.Payroll.Application.Commands.CreateBaseSalary;

namespace Modules.Payroll.Application.Validators
{
    public class CreateBaseSalaryCommandValidator : AbstractValidator<CreateBaseSalaryCommand>
    {
        public CreateBaseSalaryCommandValidator()
        {
            RuleFor(command => command.Level)
                .IsInEnum().WithMessage("Invalid level.");

            RuleFor(command => command.Money)
                .GreaterThan(0).WithMessage("Money must be greater than 0.");

            RuleFor(command => command.NumberOfStudent)
                .GreaterThanOrEqualTo(0).WithMessage("Number of students cannot be negative.");
        }
    }
}
