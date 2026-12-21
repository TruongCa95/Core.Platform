using BuildingBlocks.Helpers;
using FluentValidation;
using Modules.Payroll.Application.Commands.ApprovePayroll;
using Modules.Payroll.Application.Commands.MarkPayrollPaid;
using Modules.Payroll.Application.Commands.RevokePayrollApproval;
using Modules.Payroll.Application.Commands.UndoPayrollPaid;
using Modules.Payroll.Application.Commands.UpsertRevenueEntry;
using Modules.Payroll.Application.Queries.GetListRevenueEntry;
using Modules.Payroll.Application.Queries.GetPayrollReport;
using Modules.Payroll.Application.Queries.GetRevenueReport;

namespace Modules.Payroll.Application.Validators
{
    public class ApprovePayrollCommandValidator : AbstractValidator<ApprovePayrollCommand>
    {
        public ApprovePayrollCommandValidator()
        {
            this.MonthMustExist(x => (x.Year, x.Month));
            RuleFor(x => x.TeacherIds).NotEmpty().WithMessage("Chưa chọn giáo viên nào để duyệt.");
            this.ApplyAdjustmentRules(x => x.Adjustments, x => x.TeacherIds);
        }
    }
}
