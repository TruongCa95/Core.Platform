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
    public class MarkPayrollPaidCommandValidator : AbstractValidator<MarkPayrollPaidCommand>
    {
        public MarkPayrollPaidCommandValidator()
        {
            this.MonthMustExist(x => (x.Year, x.Month));
            RuleFor(x => x.TeacherIds).NotEmpty().WithMessage("Chưa chọn giáo viên nào.");
            this.ApplyAdjustmentRules(x => x.Adjustments, x => x.TeacherIds);
            RuleFor(x => x.PaidOn)
                .Must(d => d == null || d.Value.Date <= VietnamTime.Today.AddDays(1))
                .WithMessage("Ngày thanh toán không được ở tương lai.");
        }
    }
}
