using Domain.Entities.Payroll;
using Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Modules.Payroll.Contracts;
using static Modules.Payroll.Application.Services.TaxVersions;

namespace Modules.Payroll.Application.Services
{
    /// <summary>
    /// Finds the tax rule that applies to a teacher in a month, for payroll. The configuration itself is changed by the
    /// tax commands (Application/Commands/*Tax*).
    /// </summary>
    public sealed class TaxService : ITaxService
    {
        private readonly IUnitOfWork _unitOfWork;

        public TaxService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IReadOnlyDictionary<(Guid? TeacherId, int Year, int Month), TaxPlan>> ResolveAsync(
            IEnumerable<(Guid? TeacherId, int Year, int Month)> keys, CancellationToken cancellationToken = default)
        {
            var wanted = keys.Distinct().ToList();
            var result = new Dictionary<(Guid?, int, int), TaxPlan>();
            if (wanted.Count == 0) return result;

            var types = await _unitOfWork.TaxContractTypes.GetAll().Where(t => t.IsActive).ToListAsync(cancellationToken);
            var rules = await _unitOfWork.TaxRules.GetAll().Where(r => r.IsActive).ToListAsync(cancellationToken);
            var teacherIds = wanted.Where(k => k.TeacherId.HasValue).Select(k => k.TeacherId!.Value).Distinct().ToList();
            var profiles = teacherIds.Count == 0
                ? new List<TeacherTaxProfile>()
                : await _unitOfWork.TeacherTaxProfiles.GetAll()
                    .Where(p => p.IsActive && teacherIds.Contains(p.TeacherId)).ToListAsync(cancellationToken);

            var defaultType = types.FirstOrDefault(t => t.IsDefault) ?? types.OrderBy(t => t.DisplayOrder).FirstOrDefault();
            var typesById = types.ToDictionary(t => t.Id);
            var rulesByType = rules.GroupBy(r => r.ContractTypeId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(r => Ym(r.EffectiveYear, r.EffectiveMonth)).ToList());
            var profilesByTeacher = profiles.GroupBy(p => p.TeacherId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(p => Ym(p.EffectiveYear, p.EffectiveMonth)).ToList());

            foreach (var key in wanted)
            {
                var ym = Ym(key.Year, key.Month);
                TeacherTaxProfile? profile = null;
                if (key.TeacherId is { } teacherId && profilesByTeacher.TryGetValue(teacherId, out var history))
                    profile = history.FirstOrDefault(p => Ym(p.EffectiveYear, p.EffectiveMonth) <= ym);

                var type = profile != null && typesById.TryGetValue(profile.ContractTypeId, out var assigned) ? assigned : defaultType;
                var rule = type != null && rulesByType.TryGetValue(type.Id, out var versions)
                    ? versions.FirstOrDefault(r => Ym(r.EffectiveYear, r.EffectiveMonth) <= ym)
                    : null;

                result[key] = type == null || rule == null
                    ? TaxPlan.Fallback
                    : new TaxPlan(type.Id, type.Name, rule.Method, rule.Rate, rule.Threshold, rule.PersonalDeduction,
                        rule.DependentDeduction, ReadBrackets(rule.BracketsJson), profile?.Dependents ?? 0);
            }
            return result;
        }
    }
}
