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
    public class UndoPayrollPaidCommandValidator : AbstractValidator<UndoPayrollPaidCommand>
    {
        public UndoPayrollPaidCommandValidator() => this.MonthMustExist(x => (x.Year, x.Month));
    }
}
