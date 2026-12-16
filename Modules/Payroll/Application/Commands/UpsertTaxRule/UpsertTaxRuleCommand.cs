using Domain.Enums;
using MediatR;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Commands.UpsertTaxRule
{
    /// <summary>
    /// With an Id: changes that version (its month and its method). Without: adds a version from the given month, or
    /// replaces the version that already starts in that month.
    /// </summary>
    public class UpsertTaxRuleCommand : IRequest<Guid>
    {
        public Guid? Id { get; set; }
        public Guid ContractTypeId { get; set; }
        public int EffectiveYear { get; set; }
        public int EffectiveMonth { get; set; }
        public TaxMethod Method { get; set; }
        public decimal Rate { get; set; }
        public decimal? Threshold { get; set; }
        public decimal PersonalDeduction { get; set; }
        public decimal DependentDeduction { get; set; }
        public List<TaxBracket>? Brackets { get; set; }
        public string? Note { get; set; }
    }
}
