using Domain.Repositories;
using MediatR;
using Modules.Payroll.Contracts;
using Microsoft.EntityFrameworkCore;
using static Modules.Payroll.Application.Services.TaxVersions;

namespace Modules.Payroll.Application.Commands.DeleteTaxRule
{
    public class DeleteTaxRuleCommandHandler : IRequestHandler<DeleteTaxRuleCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPayrollTimesheetSource _timesheets;

        public DeleteTaxRuleCommandHandler(IUnitOfWork unitOfWork, IPayrollTimesheetSource timesheets)
        {
            _unitOfWork = unitOfWork;
            _timesheets = timesheets;
        }

        public async Task<bool> Handle(DeleteTaxRuleCommand request, CancellationToken cancellationToken)
        {
            var rule = await _unitOfWork.TaxRules.GetListByCondition(r => r.Id == request.Id && r.IsActive).FirstOrDefaultAsync(cancellationToken);
            if (rule == null) return false;

            var series = await _unitOfWork.TaxRules.GetAll()
                .Where(r => r.IsActive && r.ContractTypeId == rule.ContractTypeId).ToListAsync(cancellationToken);
            if (series.Count <= 1) throw new ArgumentException("Không xóa được phiên bản duy nhất của loại hợp đồng này.");

            var before = series.Select(ToVersion).ToList();
            var after = before.Where(v => v.Id != rule.Id).ToList();
            EnsureLockedMonthsUnchanged(await LockedMonthsAsync(_timesheets, cancellationToken), before, after, "cách tính thuế");

            rule.IsActive = false;
            rule.UpdatedDate = DateTime.UtcNow;
            await _unitOfWork.CompleteAsync();
            return true;
        }
    }
}
