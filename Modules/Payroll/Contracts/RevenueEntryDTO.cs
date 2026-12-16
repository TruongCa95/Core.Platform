

namespace Modules.Payroll.Contracts
{
    public sealed record RevenueEntryDTO(
        Guid Id, int Year, int Month, Guid? ClassroomId, string ClassCode, string ClassName, decimal Amount, string Note, string UpdatedBy,
        DateTime UpdatedAt);
}
