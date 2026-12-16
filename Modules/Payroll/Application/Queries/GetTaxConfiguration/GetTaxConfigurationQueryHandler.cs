using Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Payroll.Contracts;
using static Modules.Payroll.Application.Services.TaxVersions;

namespace Modules.Payroll.Application.Queries.GetTaxConfiguration
{
    public class GetTaxConfigurationQueryHandler : IRequestHandler<GetTaxConfigurationQuery, List<TaxContractTypeDTO>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPayrollTimesheetSource _timesheets;

        public GetTaxConfigurationQueryHandler(IUnitOfWork unitOfWork, IPayrollTimesheetSource timesheets)
        {
            _unitOfWork = unitOfWork;
            _timesheets = timesheets;
        }

        public async Task<List<TaxContractTypeDTO>> Handle(GetTaxConfigurationQuery request, CancellationToken cancellationToken)
        {
            var types = await _unitOfWork.TaxContractTypes.GetAll().Where(t => t.IsActive)
                .OrderBy(t => t.DisplayOrder).ThenBy(t => t.Name).ToListAsync(cancellationToken);
            var rules = await _unitOfWork.TaxRules.GetAll().Where(r => r.IsActive).ToListAsync(cancellationToken);
            var profiles = await _unitOfWork.TeacherTaxProfiles.GetAll().Where(p => p.IsActive).ToListAsync(cancellationToken);
            var locked = await LockedMonthsAsync(_timesheets, cancellationToken);

            // Teachers per type: each teacher's profile in force this month.
            var now = CurrentYm();
            var assigned = profiles
                .Where(p => Ym(p.EffectiveYear, p.EffectiveMonth) <= now)
                .GroupBy(p => p.TeacherId)
                .Select(g => g.OrderByDescending(p => Ym(p.EffectiveYear, p.EffectiveMonth)).First())
                .GroupBy(p => p.ContractTypeId)
                .ToDictionary(g => g.Key, g => g.Count());

            return types.Select(t =>
            {
                var versions = rules.Where(r => r.ContractTypeId == t.Id).ToList();
                var starts = versions.Select(r => Ym(r.EffectiveYear, r.EffectiveMonth)).ToList();
                return new TaxContractTypeDTO(
                    t.Id, t.Code, t.Name, t.Description, t.IsDefault, t.DisplayOrder, assigned.GetValueOrDefault(t.Id),
                    versions.OrderByDescending(r => Ym(r.EffectiveYear, r.EffectiveMonth))
                        .Select(r => new TaxRuleDTO(
                            r.Id, r.ContractTypeId, r.EffectiveYear, r.EffectiveMonth, r.Method, r.Rate, r.Threshold,
                            r.PersonalDeduction, r.DependentDeduction, ReadBrackets(r.BracketsJson), r.Note,
                            IsEditable(Ym(r.EffectiveYear, r.EffectiveMonth), starts, locked)))
                        .ToList());
            }).ToList();
        }
    }
}
