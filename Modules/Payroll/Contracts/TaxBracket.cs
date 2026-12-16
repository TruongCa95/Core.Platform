using BuildingBlocks.Helpers;
using System.Globalization;
using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    /// <summary>One progressive band: the rate applies to taxable income up to <see cref="UpTo"/> (null = no upper limit).</summary>
    public sealed record TaxBracket(decimal? UpTo, decimal Rate);
}
