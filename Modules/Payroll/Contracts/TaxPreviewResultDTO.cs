using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    public sealed record TaxPreviewResultDTO(decimal Gross, decimal Tax, decimal Net, string? Error);
}
