using BuildingBlocks.Helpers;
using System.Globalization;
using Domain.Enums;

namespace Modules.Payroll.Contracts
{
    public interface ITaxService
    {
        /// <summary>
        /// The plan of every (teacher, year, month) asked for: the teacher's profile in force that month (or the default
        /// contract type), and that type's rule in force that month. A null teacher gets the default type.
        /// </summary>
        Task<IReadOnlyDictionary<(Guid? TeacherId, int Year, int Month), TaxPlan>> ResolveAsync(
            IEnumerable<(Guid? TeacherId, int Year, int Month)> keys, CancellationToken cancellationToken = default);
    }
}
