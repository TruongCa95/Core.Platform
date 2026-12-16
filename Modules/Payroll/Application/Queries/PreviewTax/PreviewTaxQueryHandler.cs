using MediatR;
using Modules.Payroll.Contracts;

namespace Modules.Payroll.Application.Queries.PreviewTax
{
    public class PreviewTaxQueryHandler : IRequestHandler<PreviewTaxQuery, TaxPreviewResultDTO>
    {
        public Task<TaxPreviewResultDTO> Handle(PreviewTaxQuery request, CancellationToken cancellationToken)
        {
            var brackets = request.Brackets ?? new List<TaxBracket>();
            var error = TaxCalculator.Validate(request.Method, request.Rate, request.Threshold, request.PersonalDeduction, request.DependentDeduction, brackets);
            if (error != null) return Task.FromResult(new TaxPreviewResultDTO(request.Gross, 0, request.Gross, error));

            var plan = new TaxPlan(Guid.Empty, string.Empty, request.Method, request.Rate, request.Threshold, request.PersonalDeduction,
                request.DependentDeduction, brackets, Math.Max(0, request.Dependents));
            var tax = plan.Compute(request.Gross);
            return Task.FromResult(new TaxPreviewResultDTO(request.Gross, tax, request.Gross - tax, null));
        }
    }
}
