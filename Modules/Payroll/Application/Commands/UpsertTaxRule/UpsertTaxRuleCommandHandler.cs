using Domain.Entities.Payroll;
using Domain.Enums;
using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Payroll.Contracts;
using static Modules.Payroll.Application.Services.TaxVersions;

namespace Modules.Payroll.Application.Commands.UpsertTaxRule
{
    public class UpsertTaxRuleCommandHandler : IRequestHandler<UpsertTaxRuleCommand, Guid>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPayrollTimesheetSource _timesheets;

        public UpsertTaxRuleCommandHandler(IUnitOfWork unitOfWork, IPayrollTimesheetSource timesheets)
        {
            _unitOfWork = unitOfWork;
            _timesheets = timesheets;
        }

        public async Task<Guid> Handle(UpsertTaxRuleCommand request, CancellationToken cancellationToken)
        {
            // The month and the method's figures were checked by UpsertTaxRuleCommandValidator.
            var progressive = request.Method == TaxMethod.Progressive;
            var brackets = progressive ? request.Brackets ?? new List<TaxBracket>() : new List<TaxBracket>();

            // What is stored: fields the method does not use are cleared.
            var rate = progressive ? 0 : request.Rate;
            var threshold = request.Method == TaxMethod.Threshold ? request.Threshold : null;
            var personal = progressive ? request.PersonalDeduction : 0;
            var dependent = progressive ? request.DependentDeduction : 0;

            // Entities to change are loaded with GetListByCondition, which is tracked; GetAll() is not.
            TaxRule? edited = null;
            if (request.Id is { } id && id != Guid.Empty)
            {
                edited = await _unitOfWork.TaxRules.GetListByCondition(r => r.Id == id && r.IsActive).FirstOrDefaultAsync(cancellationToken)
                         ?? throw new KeyNotFoundException("Không tìm thấy phiên bản cách tính thuế.");
            }
            var typeId = edited?.ContractTypeId ?? request.ContractTypeId;
            var typeExists = await _unitOfWork.TaxContractTypes.GetAll().AnyAsync(t => t.Id == typeId && t.IsActive, cancellationToken);
            if (!typeExists) throw new KeyNotFoundException("Không tìm thấy loại hợp đồng.");

            var series = await _unitOfWork.TaxRules.GetListByCondition(r => r.ContractTypeId == typeId).ToListAsync(cancellationToken);
            var start = Ym(request.EffectiveYear, request.EffectiveMonth);
            var sameMonth = series.FirstOrDefault(r => r.IsActive && r.Id != edited?.Id && Ym(r.EffectiveYear, r.EffectiveMonth) == start);
            if (edited != null && sameMonth != null)
                throw new ArgumentException($"Đã có phiên bản áp dụng từ tháng {MonthLabel(start)}. Hãy sửa phiên bản đó hoặc chọn tháng khác.");

            // A new version in a month that already has one replaces it.
            var target = edited ?? sameMonth;

            var before = series.Where(r => r.IsActive).Select(ToVersion).ToList();
            var after = before.Where(v => v.Id != target?.Id)
                .Append(new TaxVersion(target?.Id ?? Guid.Empty, start, RuleMeaning(request.Method, rate, threshold, personal, dependent, brackets)))
                .ToList();
            EnsureLockedMonthsUnchanged(await LockedMonthsAsync(_timesheets, cancellationToken), before, after, "cách tính thuế");

            // The (type, month) index is unique and counts deleted versions too, so a deleted version in that month is
            // reused. A version moved there leaves its own row deleted (all of this is one save, so no row is removed).
            var deletedInMonth = series.FirstOrDefault(r => !r.IsActive && Ym(r.EffectiveYear, r.EffectiveMonth) == start);
            if (deletedInMonth != null)
            {
                if (target != null)
                {
                    target.IsActive = false;
                    target.UpdatedDate = DateTime.UtcNow;
                }
                target = deletedInMonth;
            }

            var isNew = target == null;
            var rule = target ?? new TaxRule { ContractTypeId = typeId, CreatedDate = DateTime.UtcNow };
            rule.IsActive = true;
            rule.EffectiveYear = request.EffectiveYear;
            rule.EffectiveMonth = request.EffectiveMonth;
            rule.Method = request.Method;
            rule.Rate = rate;
            rule.Threshold = threshold;
            rule.PersonalDeduction = personal;
            rule.DependentDeduction = dependent;
            rule.BracketsJson = WriteBrackets(brackets);
            rule.Note = request.Note?.Trim() ?? string.Empty;
            rule.UpdatedDate = DateTime.UtcNow;

            // AddAsync saves at once, so a new row is added only once it is filled in.
            if (isNew) await _unitOfWork.TaxRules.AddAsync(rule);
            await _unitOfWork.CompleteAsync();
            return rule.Id;
        }
    }
}
