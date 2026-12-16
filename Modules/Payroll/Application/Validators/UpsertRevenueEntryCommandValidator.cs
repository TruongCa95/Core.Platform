using BuildingBlocks.Helpers;
using FluentValidation;
using Modules.Payroll.Application.Commands.ApprovePayroll;
using Modules.Payroll.Application.Commands.MarkPayrollPaid;
using Modules.Payroll.Application.Commands.RevokePayrollApproval;
using Modules.Payroll.Application.Commands.UndoPayrollPaid;
using Modules.Payroll.Application.Commands.UpsertRevenueEntry;
using Modules.Payroll.Application.Commands.UpsertTeacherClassMonthlyKPI;
using Modules.Payroll.Application.Queries.GetListRevenueEntry;
using Modules.Payroll.Application.Queries.GetPayrollReport;
using Modules.Payroll.Application.Queries.GetRevenueReport;

namespace Modules.Payroll.Application.Validators
{
    public class UpsertRevenueEntryCommandValidator : AbstractValidator<UpsertRevenueEntryCommand>
    {
        public UpsertRevenueEntryCommandValidator()
        {
            this.MonthMustExist(x => (x.Year, x.Month));
            // Negative amounts are allowed for refunds; zero says nothing.
            RuleFor(x => x.Amount).NotEqual(0).WithMessage("Số tiền phải khác 0.");
            RuleFor(x => x.Amount).Must(a => Math.Abs(a) <= 1_000_000_000_000m).WithMessage("Số tiền quá lớn.");
        }
    }
}
