using Domain.Enums;

namespace Modules.Approval.Application.Services
{
    /// <summary>The effective mode of a process for some units in a month (doc 08 §2.5).</summary>
    public interface IApprovalModeResolver
    {
        Task<ApprovalMode> GetModeAsync(string processType, IReadOnlyCollection<Guid> orgUnitIds, int year, int month, CancellationToken cancellationToken = default);
    }
}
