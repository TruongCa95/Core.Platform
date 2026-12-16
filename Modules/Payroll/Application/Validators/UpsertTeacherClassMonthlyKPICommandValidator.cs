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
    public class UpsertTeacherClassMonthlyKPICommandValidator : AbstractValidator<UpsertTeacherClassMonthlyKPICommand>
    {
        public UpsertTeacherClassMonthlyKPICommandValidator()
        {
            this.MonthMustExist(x => (x.Year, x.Month));
            RuleFor(x => x.KPI).IsInEnum().WithMessage("Mức KPI không hợp lệ.");
        }
    }
}
