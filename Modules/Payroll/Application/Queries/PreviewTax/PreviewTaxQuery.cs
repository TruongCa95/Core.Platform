using Domain.Enums;
using MediatR;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.PreviewTax
{
    /// <summary>Tax of a sample income under a rule being edited, with the same arithmetic as payroll.</summary>
    public class PreviewTaxQuery : IRequest<TaxPreviewResultDTO>
    {
        public TaxMethod Method { get; set; }
        public decimal Rate { get; set; }
        public decimal? Threshold { get; set; }
        public decimal PersonalDeduction { get; set; }
        public decimal DependentDeduction { get; set; }
        public List<TaxBracket>? Brackets { get; set; }
        public decimal Gross { get; set; }
        public int Dependents { get; set; }
    }
}
